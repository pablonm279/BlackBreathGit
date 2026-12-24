// Simulador de balance - El Aliento Negro
// Purificadora (IDClase 3). Fervor: 1 + Esperanza/15 al empezar (opción de la batalla); da barrera y +1dFervor divino.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class PurificadoraSim
  {
    public const string Fervor = "Fervor";
    public static int F(SimUnidad u) { return (int)u.Contador(Fervor); }

    public static void Cambiar(SimUnidad u, int n)
    {
      u.Contadores[Fervor] = Math.Max(0, u.Contador(Fervor) + n);
    }

    public static bool EsImpuro(SimUnidad u) { return u.TieneTag("Nomuerto") || u.TieneTag("Etereo"); }

    /// <summary>Aliados (lado propio) a distancia Chebyshev &lt;= r (Casilla.ObtenerCasillasAlrededor).</summary>
    public static List<SimUnidad> AliadosAlrededor(SimBatalla b, SimUnidad u, int r, bool incluirse)
    {
      return b.Aliados(u).Where(a => (incluirse || a != u) && Math.Max(Math.Abs(a.PosX - u.PosX), Math.Abs(a.PosY - u.PosY)) <= r).ToList();
    }

    /// <summary>SalmoPurificador.RemoverEstadosNegativos + debuffs removibles. Devuelve cuántos quitó.</summary>
    public static int QuitarNegativos(SimUnidad a, int n)
    {
      int q = 0;
      int Quitar(ref int e) { if (n > 0 && e > 0) { e = 0; n--; q++; } return e; }
      Quitar(ref a.Ardiendo); Quitar(ref a.Congelado); Quitar(ref a.Aturdido); Quitar(ref a.Inmovil); Quitar(ref a.Acido);
      Quitar(ref a.Sangrado); Quitar(ref a.Veneno);
      if (n > 0 && a.APModificador < 0) { a.APModificador = 0; n--; q++; }
      Quitar(ref a.ResistenciasReducidas); Quitar(ref a.Condenado);
      foreach (SimBuff bf in a.Buffs.Where(x => x.EsDebuff && x.Nombre != "Esfuerzo").ToList())
      {
        if (n <= 0) break;
        a.RemoverBuff(bf);
        n--; q++;
      }

      return q;
    }

    public static int Negativos(SimUnidad a)
    {
      int c = 0;
      foreach (int e in new[] { a.Ardiendo, a.Congelado, a.Aturdido, a.Inmovil, a.Acido, a.Sangrado, a.Veneno, a.ResistenciasReducidas, a.Condenado }) if (e > 0) c++;
      if (a.APModificador < 0) c++;
      return c + a.Buffs.Count(x => x.EsDebuff && x.Nombre != "Esfuerzo");
    }
  }

  /// <summary>Golpe con Bastón: melee, 1d8 + Fuerza contundente (+5% pifia).</summary>
  [ModeloDe("GolpeBaston", Hash = "f4f284e7696a")]
  public sealed class GolpeBastonSim : AtaqueHeroe
  {
    public GolpeBastonSim()
    {
      CostoAP = 3; Esforzable = 1; EsMelee = true; Alcance = 1; Ancho = 1; Dados = 1; Caras = 8; TipoDanio = 3; PifiaExtra = 1;
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 0); }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 0); }
  }

  /// <summary>Llama Divina: 3d6 + fijo + Poder divino, alcance 5. Al impactar: TS Fortaleza 8+Poder (+1 nv2) o Ardiendo 3 (+2 4b); nomuertos/etéreos mueren. 4a: +1 Fervor si mata.</summary>
  [ModeloDe("LlamaDivina", Hash = "751f4b5dd6e8")]
  public sealed class LlamaDivinaSim : AtaqueHeroe
  {
    int fijo = 4;

    public LlamaDivinaSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 3; EsMelee = false; OrigenMagico = true; Alcance = 5; Ancho = 1; Dados = 3; Caras = 6; TipoDanio = 11; Atr = Stat.Poder;
    }

    public override void Configurar()
    {
      base.Configurar();
      fijo = D.I("danioFijo", 4 + (Nivel > 2 ? 3 : 0));
    }

    int DC => (int)(8 + Duenio.Get(Stat.Poder)) + (Nivel > 1 ? 1 : 0);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double v = ValorAtaque(b, t, Bonus, CritHab, fijo);
      double pFalla = Math.Max(0, Math.Min(1, (DC - 1 - t.AtributoTS(1)) / 20.0));
      if (PurificadoraSim.EsImpuro(t)) v += pFalla * t.HP * 0.7;
      else if (t.Ardiendo > -1) v += pFalla * 4;
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      AntesDeAtacar(b, t);
      int r = b.TiradaAtaque(this, Duenio, t, tirada, Duenio.Get(Atr), Bonus, Duenio.Get(Stat.CritDado) + CritHab, PifiaExtra);
      if (r == -1) Duenio.AP = 0;
      if (r <= 0) { b.FalloAtaque(t, Duenio, EsMelee); t.AplicarDebuffPorAtaquesReiterados(1); return; }
      double d = b.TirarDanio(Duenio, Dados, Caras) + fijo + Duenio.Get(Stat.Poder);
      d = d / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      Efecto(b, t);
      if (r == 1) d -= d / 2;
      if (t.Viva) b.RecibirDanio(t, d, TipoDanio, r == 3, Duenio, this);
      t.AplicarDebuffPorAtaquesReiterados(1);
      if (Nivel == 4 && !t.Viva) PurificadoraSim.Cambiar(Duenio, 1);
    }

    void Efecto(SimBatalla b, SimUnidad t)
    {
      if (!b.TiradaSalvacion(t, 1, DC)) return;
      if (PurificadoraSim.EsImpuro(t)) b.RecibirDanio(t, t.HPMax + 1, 10, false, Duenio, this);
      else b.AplicarEstado(t, EstadoSim.Ardiendo, 3 + (Nivel == 5 ? 2 : 0), Duenio);
    }
  }

  /// <summary>Castigar a los Malvados: reacción en un enemigo; cada vez que haga daño, TS Mental 10+Poder (+1 nv2) o pierde el PA y recibe 1d6 + Poder + 1/3 del daño hecho (1/2 en 4b). 2 usos (3 en 4a).</summary>
  [ModeloDe("CastigaraLosMalvados", Hash = "0d7908d21160")]
  public sealed class CastigarMalvadosSim : SimHabilidad
  {
    public CastigarMalvadosSim()
    {
      CostoAP = 2; CostoPM = 1; CooldownMax = 5; EsMelee = false; EsHostil = true; OrigenMagico = true;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return b.Rivales(Duenio).Where(t => t.Escondido <= 0).ToList(); }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      if (t.Habilidades.Any(h => h is ReaccionCastigarSim)) return 0;
      double ofensiva = t.Habilidades.Count(h => h.EsHostil && !h.EsPasiva);
      if (ofensiva == 0) return 0;
      return 3 + Math.Min(t.HP, 20) * 0.15;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      t.Habilidades.RemoveAll(h => h is ReaccionCastigarSim);
      var r = new ReaccionCastigarSim { Duenio = t, Batalla = b, Nivel = Nivel, Tipo = "ReaccionCastigarMalvados", Purificadora = Duenio, Usos = Nivel == 4 ? 3 : 2 };
      r.D = new DatosHabilidad { Tipo = r.Tipo, Base = "Reaccion" };
      t.Habilidades.Add(r);
    }
  }

  [ModeloDe("ReaccionCastigarMalvados", Hash = "8a2ee6bc7e70")]
  public sealed class ReaccionCastigarSim : SimHabilidad
  {
    public SimUnidad Purificadora;
    public int Usos = 2;
    public override bool EsPasiva => true;

    public override void AlHacerDanio(SimUnidad victima, int danio, int tipo, SimHabilidad hab)
    {
      if (victima == null || victima.Lado == Duenio.Lado || Usos <= 0) return;
      SimBatalla b = Batalla;
      double dc = Purificadora.Get(Stat.Poder) + 10 + (Nivel > 1 ? 1 : 0);
      if (b.TiradaSalvacion(Duenio, 3, dc))
      {
        Duenio.AP = 0;
        double d = b.TirarDanio(Duenio, 1, 6) + Purificadora.Get(Stat.Poder) + danio / (Nivel == 5 ? 2.0 : 3.0);
        b.L(Duenio + " sufre Castigar a los Malvados");
        b.RecibirDanio(Duenio, d, 11, false, Purificadora, this);
        if (--Usos == 0) Duenio.Habilidades.Remove(this);
      }
      else
      {
        Duenio.Habilidades.Remove(this);
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Enmendar: cura 4-18 + Poder + Fervor (+1 nv2, +2 nv3) a un aliado a 4 casillas. Gasta 1 Fervor (no en 4a).</summary>
  [ModeloDe("Enmendar", Hash = "4dfb71a0babb")]
  public sealed class EnmendarSim : SimHabilidad
  {
    public EnmendarSim()
    {
      CostoAP = 3; CostoPM = 1; CooldownMax = 2; EsMelee = false; EsHostil = false;
    }

    public override bool Disponible(SimBatalla b)
    {
      if (Nivel != 4 && PurificadoraSim.F(Duenio) < 1) return false;
      return base.Disponible(b);
    }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return PurificadoraSim.AliadosAlrededor(b, Duenio, 4, true); }

    double Media => 11 + Duenio.Get(Stat.Poder) + PurificadoraSim.F(Duenio) + (Nivel > 1 ? 1 : 0) + (Nivel > 2 ? 2 : 0);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double falta = t.HPMax - t.HP;
      if (falta < Media * 0.6 && t.HP / Math.Max(1, t.HPMax) > 0.5) return 0;
      return Math.Min(falta, Media) * 0.9 - 2;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double cura = b.Rng.Rango(4, 19) + Duenio.Get(Stat.Poder) + PurificadoraSim.F(Duenio) + (Nivel > 1 ? 1 : 0) + (Nivel > 2 ? 2 : 0);
      b.Curar(t, cura, true, Duenio);
      if (Nivel != 4) PurificadoraSim.Cambiar(Duenio, -1);
    }
  }

  /// <summary>Salmo Purificador: gasta 1 Fervor; quita 1 estado/debuff (2 nv2, 3 en 4a) al aliado y a los que tenga alrededor.</summary>
  [ModeloDe("SalmoPurificador", Hash = "d813476b8d37")]
  public sealed class SalmoPurificadorSim : SimHabilidad
  {
    public SalmoPurificadorSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    int Cant => 1 + (Nivel > 1 ? 1 : 0) + (Nivel == 4 ? 1 : 0);

    public override bool Disponible(SimBatalla b) { return PurificadoraSim.F(Duenio) >= 1 && base.Disponible(b); }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return PurificadoraSim.AliadosAlrededor(b, Duenio, 4, true); }

    List<SimUnidad> Grupo(SimBatalla b, SimUnidad t)
    {
      var l = new List<SimUnidad> { t };
      l.AddRange(PurificadoraSim.AliadosAlrededor(b, t, 1, false));
      return l;
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int n = Grupo(b, t).Sum(a => Math.Min(Cant, PurificadoraSim.Negativos(a)));
      return n >= 2 ? n * 3 - 2 : 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      PurificadoraSim.Cambiar(Duenio, -1);
      foreach (SimUnidad a in Grupo(b, t)) PurificadoraSim.QuitarNegativos(a, Cant);
    }
  }

  /// <summary>Escudo de Fe: zona 3x3 propia (3 turnos, 4 en 4a): al empezar el turno encima, Escudado por Fe 1 turno (+Fervor a las TS, +3xFervor barrera, +1 def nv3; 4b cura 2-12).</summary>
  [ModeloDe("EscudodeFe", Hash = "9c11097a51c6")]
  public sealed class EscudoDeFeSim : SimHabilidad
  {
    public EscudoDeFeSim()
    {
      CostoAP = 3; CostoPM = 2; Esforzable = 1; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return PurificadoraSim.AliadosAlrededor(b, Duenio, 8, true); }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int f = PurificadoraSim.F(Duenio);
      if (f < 1) return 0;
      int n = PurificadoraSim.AliadosAlrededor(b, t, 1, true).Count(a => !a.TieneBuff("Escudado por Fe"));
      return n >= 2 ? n * (1.5 + f * 1.5) - 3 : 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int fervor = PurificadoraSim.F(Duenio);
      int nivel = Nivel;
      for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
          int x = t.PosX + dx, y = t.PosY + dy;
          if (x < 1 || x > 3 || y < 1 || y > 5) continue;
          b.ColocarTrampa(new SimTrampa { Nombre = "Escudo de Fe", Lado = Duenio.Lado, X = x, Y = y, Creador = Duenio, Usos = 30, Duracion = 3 + (nivel == 4 ? 1 : 0), Persistente = true, Favorable = true, SoloRivales = false,
            Efecto = u =>
            {
              if (u.Lado != Duenio.Lado || u.TieneBuff("Escudado por Fe")) return;
              var bf = new SimBuff { Nombre = "Escudado por Fe", Duracion = 1, Barrera = 3 * fervor }.Con(Stat.TSReflejos, fervor).Con(Stat.TSMental, fervor).Con(Stat.TSFortaleza, fervor);
              if (nivel > 2) bf.Con(Stat.Defensa, 1);
              u.AplicarBuff(bf);
              if (nivel == 5) b.Curar(u, b.Rng.Rango(2, 13), true, Duenio);
            } });
        }
    }
  }

  /// <summary>Luz Cegadora: área de 6 casillas (columna y la de atrás, 3 filas), alcance 3. TS Reflejos 9+Poder (+1 nv2) o Ciego 2 turnos. Daño divino (2-11 + Poder, +1d6 nv3) x0.8 solo a nomuertos/etéreos (4b: 1/3 al resto).</summary>
  [ModeloDe("LuzCegadora", Hash = "68f7bc92cb0f")]
  public sealed class LuzCegadoraSim : SimHabilidad
  {
    public LuzCegadoraSim()
    {
      CostoAP = 4; CostoPM = 1; Esforzable = 1; CooldownMax = 3; EsMelee = false; EsHostil = true; OrigenMagico = true; Alcance = 3; Ancho = 2;
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad c)
    {
      return b.Vivas(c.Lado).Where(x => (x.PosX == c.PosX || x.PosX == c.PosX - 1) && Math.Abs(x.PosY - c.PosY) <= 1).ToList();
    }

    double DC => 9 + Duenio.Get(Stat.Poder) + (Nivel > 1 ? 1 : 0);

    public override double Valor(SimBatalla b, SimUnidad c)
    {
      double v = 0;
      foreach (SimUnidad t in Afectados(b, c))
      {
        double pf = Math.Max(0, Math.Min(1, (DC - 1 - t.AtributoTS(2)) / 20.0));
        if (!t.InmuneCeguera && !t.TieneBuff("Ciego")) v += pf * 5;
        double d = (6.5 + Duenio.Get(Stat.Poder) + (Nivel > 2 ? 3.5 : 0)) * 0.8;
        if (PurificadoraSim.EsImpuro(t)) v += d; else if (Nivel == 5) v += d / 3;
      }

      return v - 3;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!t.InmuneCeguera && b.TiradaSalvacion(t, 2, DC))
      {
        t.RemoverBuff("Ciego");
        t.AplicarBuff(new SimBuff { Nombre = "Ciego", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Ataque, -3).Con(Stat.Defensa, -2).Con(Stat.TSReflejos, -1));
      }

      double d = b.Rng.Rango(2, 12) + Duenio.Get(Stat.Poder);
      if (Nivel > 2) d += b.Rng.Rango(1, 7);
      d *= 0.8;
      if (PurificadoraSim.EsImpuro(t)) b.RecibirDanio(t, d, 11, false, Duenio, this);
      else if (Nivel == 5) b.RecibirDanio(t, d / 3, 11, false, Duenio, this);
    }
  }

  /// <summary>Purificación: un enemigo; (2 + 1d5 + Poder/2) x (1 + Fervor) divino; TS Reflejos 9+Poder o Ardiendo 2 y daño x2. Gasta todo el Fervor.</summary>
  [ModeloDe("Purificacion", Hash = "908faec36276")]
  public sealed class PurificacionSim : SimHabilidad
  {
    public PurificacionSim()
    {
      CostoAP = 6; Esforzable = 3; CooldownMax = 5; EsMelee = false; EsHostil = true; Alcance = 10; Ancho = 10;
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int f = PurificadoraSim.F(Duenio);
      if (f < 2) return 0;
      double pf = Math.Max(0, Math.Min(1, (9 + Duenio.Get(Stat.Poder) - 1 - t.AtributoTS(2)) / 20.0));
      double d = (5 + Duenio.Get(Stat.Poder) / 2) * (1 + f) * (1 + pf);
      d = DanioMitigadoEstimado(t, d, 11, false);
      return PuntajeDanio(t, d, t.HP <= d ? 0.6 : 0) - f * 2;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double d = (2 + b.Rng.Rango(1, 6) + Duenio.Get(Stat.Poder) / 2) * (1 + PurificadoraSim.F(Duenio));
      if (b.TiradaSalvacion(t, 2, 9 + Duenio.Get(Stat.Poder)))
      {
        b.AplicarEstado(t, EstadoSim.Ardiendo, 2, Duenio);
        d *= 2;
      }

      b.RecibirDanio(t, d, 11, false, Duenio, this);
      Duenio.Contadores[PurificadoraSim.Fervor] = 0;
    }
  }

  // ---------- Pasivas de ClasePurificadora ----------

  /// <summary>Fervor (barrera y bonus divino cada turno), Alma Endeble (según el tier del Aliento Negro).</summary>
  [PasivaDeClase(3, Script = "ClasePurificadora", Hash = "625549101470")]
  public sealed class ClasePurificadoraSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    int barreraDada;

    public override void AlEmpezarBatalla()
    {
      Duenio.Contadores[PurificadoraSim.Fervor] = Duenio.Datos.S("Cantidad_Fervor") + 1 + Batalla.Op.Esperanza / 15;
      int tier = Batalla.Op.TierAlientoNegro;
      SimBuff a = null;
      if (tier == 2) a = new SimBuff { Nombre = "Afligida I", EsDebuff = true }.Con(Stat.TSMental, -1).Con(Stat.TSFortaleza, -1);
      if (tier == 3) a = new SimBuff { Nombre = "Afligida II", EsDebuff = true }.Con(Stat.TSMental, -2).Con(Stat.TSFortaleza, -2).Con(Stat.DanioPct, -10);
      if (tier == 4) a = new SimBuff { Nombre = "Afligida III", EsDebuff = true }.Con(Stat.TSMental, -3).Con(Stat.TSFortaleza, -2).Con(Stat.DanioPct, -15).Con(Stat.ValMax, -1);
      if (tier > 4) a = new SimBuff { Nombre = "Afligida IV", EsDebuff = true }.Con(Stat.TSMental, -4).Con(Stat.TSFortaleza, -3).Con(Stat.DanioPct, -25).Con(Stat.ValMax, -1);
      if (a != null) Duenio.AplicarBuff(a);
    }

    public override void AlIniciarTurnoDuenio()
    {
      int f = PurificadoraSim.F(Duenio);
      Duenio.Barrera = Math.Max(0, Duenio.Barrera - barreraDada);
      Duenio.RemoverBuff("Fervor");
      barreraDada = 0;
      if (f > 0)
      {
        Duenio.Barrera += f;
        barreraDada = f;
        Duenio.AplicarBuff(new SimBuff { Nombre = "Fervor", Duracion = 1 }.Con(Stat.BonusDivino, f));
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Aura Sagrada: con Fervor (siempre en 4a), aliados +1 dado divino (+1 nv3) y +1 barrera (+1 nv2) 2 turnos; 4b con Fervor > 2: +2 y +2 más.</summary>
  [PasivaDeClase(3, Script = "ClasePurificadora", Hash = "625549101470")]
  public sealed class AuraSagradaSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    int dada;

    public override void AlIniciarTurnoDuenio()
    {
      int n = (int)Duenio.Datos.S("PASIVA_AuraSagrada");
      int f = PurificadoraSim.F(Duenio);
      foreach (SimUnidad a in Batalla.Aliados(Duenio).ToList())
      {
        if (a.TieneBuff("Aura Sagrada"))
        {
          a.Barrera = Math.Max(0, a.Barrera - dada);
          a.RemoverBuff("Aura Sagrada");
        }
      }

      dada = 0;
      if (!((n > 0 && f > 0) || n == 4)) return;
      bool extra = n == 5 && f > 2;
      dada = 1 + (n > 1 ? 1 : 0) + (extra ? 2 : 0);
      foreach (SimUnidad a in Batalla.Aliados(Duenio).Where(x => x != Duenio).ToList())
      {
        a.AplicarBuff(new SimBuff { Nombre = "Aura Sagrada", Duracion = 2 }.Con(Stat.BonusDivino, 1 + (n > 2 ? 1 : 0) + (extra ? 2 : 0)));
        a.Barrera += dada;
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Ecos Divinos: cada turno un Eco en una casilla vacía al azar (propia o enemiga), 2 turnos. Al pisarlo o entrar en una casilla ortogonal adyacente, aliado herido: cura 4-13 (+2 nv2, +2 nv3, +5 4a) y +1 Valentía (+1 Fervor si es ella); enemigo: daño divino igual (+5 en 4b).</summary>
  [PasivaDeClase(3, Script = "ClasePurificadora", Hash = "625549101470")]
  public sealed class EcosDivinosSim : SimHabilidad
  {
    public override bool EsPasiva => true;

    public override void AlIniciarTurnoDuenio()
    {
      int n = (int)Duenio.Datos.S("PASIVA_EcosDivinos");
      if (n <= 0) return;
      SimBatalla b = Batalla;
      int otro = Duenio.Lado == 1 ? 2 : 1;
      int pref = b.Rng.Rango(0, 2) == 0 ? Duenio.Lado : otro;
      foreach (int lado in new[] { pref, pref == otro ? Duenio.Lado : otro })
      {
        var libres = new List<(int, int)>();
        for (int x = 1; x <= 3; x++)
          for (int y = 1; y <= 5; y++)
            if (b.En(lado, x, y) == null && !b.Trampas.Any(t => t.Lado == lado && t.X == x && t.Y == y)) libres.Add((x, y));
        if (libres.Count == 0) continue;
        var (cx, cy) = libres[b.Rng.Rango(0, libres.Count)];
        b.ColocarTrampa(new SimTrampa { Nombre = "Eco Divino", Lado = lado, X = cx, Y = cy, Creador = Duenio, Usos = 1, Duracion = 2, Persistente = false, Favorable = true, SoloRivales = false,
          Efecto = u =>
          {
            int r = b.Rng.Rango(1, 11) + 3 + (n > 1 ? 2 : 0) + (n > 2 ? 2 : 0);
            if (u.Lado == Duenio.Lado)
            {
              if (n == 4) r += 5;
              b.Curar(u, r, true, Duenio);
              b.SumarValentia(u, 1);
              if (u == Duenio) PurificadoraSim.Cambiar(Duenio, 1);
            }
            else
            {
              if (n == 5) r += 5;
              b.RecibirDanio(u, r, 11, false, Duenio, null, ignoraArmadura: true);
            }
          } });
        break;
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
