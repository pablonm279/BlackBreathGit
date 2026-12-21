// Simulador de balance - El Aliento Negro
// Caballero (IDClase 1): kit completo. NIVEL de habilidad: 1-3, 4 = 4a, 5 = 4b.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  /// <summary>Marca de Sigues Tú: la próxima Corte Vertical / Partir del Caballero que marcó gana +5 ataque y +8 daño.</summary>
  public static class MarcaSiguesTuSim
  {
    public const string Nombre = "MarcaSiguesTu";

    public static SiguesTuSim DelCaballero(SimUnidad caballero)
    {
      return caballero.Habilidades.OfType<SiguesTuSim>().FirstOrDefault();
    }

    /// <summary>Si el objetivo tiene la marca de este caballero la consume y devuelve (bonusAtaque, critExtra, danio).</summary>
    public static bool Consumir(SimUnidad caballero, SimUnidad objetivo, out int atk, out int crit, out int danio)
    {
      atk = crit = danio = 0;
      SimBuff m = objetivo.Buffs.FirstOrDefault(x => x.Nombre == Nombre && x.Origen == caballero);
      if (m == null) return false;
      objetivo.RemoverBuff(m);
      int nivel = DelCaballero(caballero)?.Nivel ?? 1;
      atk = 5;
      danio = 8;
      if (nivel > 1) crit += 2;
      if (nivel > 2) danio += 2;
      return true;
    }

    public static bool Tiene(SimUnidad caballero, SimUnidad objetivo)
    {
      return objetivo.Buffs.Any(x => x.Nombre == Nombre && x.Origen == caballero);
    }
  }

  [ModeloDe("Cortevertical", Hash = "21f1e7ae914e")]
  public sealed class CorteVerticalSim : AtaqueHeroe
  {
    public CorteVerticalSim()
    {
      CostoAP = 3; Esforzable = 1; EsMelee = true; Alcance = 1; Ancho = 1; Bonus = 1; Dados = 2; Caras = 8; TipoDanio = 1; PifiaExtra = 1;
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      bool marca = MarcaSiguesTuSim.Tiene(Duenio, t);
      int nivelST = MarcaSiguesTuSim.DelCaballero(Duenio)?.Nivel ?? 1;
      return ValorAtaque(b, t, Bonus + (marca ? 5 : 0), CritHab + (marca && nivelST > 1 ? 2 : 0), marca ? (nivelST > 2 ? 10 : 8) : 0);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      MarcaSiguesTuSim.Consumir(Duenio, t, out int atk, out int crit, out int danio);
      Atacar(b, t, tirada, Bonus + atk, CritHab + crit, danio);
    }

    /// <summary>Usado por la reacción de Postura Defensiva (gratis, tirada nueva).</summary>
    public void Contraataque(SimBatalla b, SimUnidad t)
    {
      PifiaValentiaAplicadaEnUso = false;
      if (b.ResisteMagia(this, t)) return;
      AplicarEfectos(b, t, b.D20(Duenio));
      PifiaValentiaAplicadaEnUso = false;
    }
  }

  /// <summary>Corte Horizontal: elige una casilla en su fila (alcance 2) y golpea esa columna en la fila y las adyacentes.</summary>
  [ModeloDe("CorteHorizontal", Hash = "ec2e77d362ba")]
  public sealed class CorteHorizontalSim : AtaqueHeroe
  {
    public CorteHorizontalSim()
    {
      CostoAP = 4; Esforzable = 1; CooldownMax = 2; EsMelee = true; Alcance = 2; Ancho = 0; Bonus = 0; Dados = 2; Caras = 6; TipoDanio = 2; PifiaExtra = 1;
    }

    public override void Configurar()
    {
      base.Configurar();
      if (Nivel > 2) Bonus += 1; // BonusAtaqueTotal del juego: bonusAtaque + 1 desde nivel 3.
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo)
    {
      return b.Vivas(objetivo.Lado).Where(x => x.PosX == objetivo.PosX && Math.Abs(x.PosY - objetivo.PosY) <= 1).ToList();
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      // Casillas en su fila; se apunta a la unidad, el tajo cubre la columna (±1 fila).
      // Para apuntar a una casilla vacía con vecinos ocupados se usan las unidades de filas vecinas como "centro" desplazado.
      var r = ObjetivosHostiles(b, Alcance, 1);
      return r;
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      // Centro real: la casilla de su fila en la columna de t.
      double v = 0;
      foreach (SimUnidad x in AfectadosDesdeFila(b, t)) v += ValorAtaque(b, x, Bonus, CritHab, 0) + 2;
      return v;
    }

    List<SimUnidad> AfectadosDesdeFila(SimBatalla b, SimUnidad t)
    {
      int fila = Duenio.PosY;
      return b.Vivas(t.Lado).Where(x => x.PosX == t.PosX && Math.Abs(x.PosY - fila) <= 1).ToList();
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      foreach (SimUnidad t in AfectadosDesdeFila(b, objetivo))
      {
        if (!t.Viva || b.ResisteMagia(this, t)) continue;
        AplicarEfectos(b, t, tirada);
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = Atacar(b, t, tirada, Bonus, CritHab, 0, Nivel > 1 ? 2 : 0);
      if (r > 0 && t.Viva)
      {
        int dc = Nivel == 5 ? 13 : 12, st = Nivel == 5 ? 4 : 3;
        if (b.TiradaSalvacion(t, 1, dc)) b.AplicarEstado(t, EstadoSim.Sangrado, st, Duenio);
      }
    }
  }

  /// <summary>Partir: 2d10 + Fuerza + 5 (+4 nv2), +2 ataque nv3, +1 crítico nv4b. Si mata: TS Mental 13 (15 nv4a) o Aterrorizado a todos los enemigos.</summary>
  [ModeloDe("Partir", Hash = "052e7d3512fd")]
  public sealed class PartirSim : AtaqueHeroe
  {
    public PartirSim()
    {
      CostoAP = 4; Esforzable = 1; CooldownMax = 3; EsMelee = true; Alcance = 1; Ancho = 1; Bonus = 0; Dados = 2; Caras = 10; TipoDanio = 2; PifiaExtra = 1;
    }

    int BonusTotal => Bonus + (Nivel > 2 ? 2 : 0);
    int CritTotal => CritHab + (Nivel == 5 ? 1 : 0);
    int Plano => 5 + (Nivel > 1 ? 4 : 0);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      bool marca = MarcaSiguesTuSim.Tiene(Duenio, t);
      int nivelST = MarcaSiguesTuSim.DelCaballero(Duenio)?.Nivel ?? 1;
      double v = ValorAtaque(b, t, BonusTotal + (marca ? 5 : 0), CritTotal + (marca && nivelST > 1 ? 2 : 0), Plano + (marca ? (nivelST > 2 ? 10 : 8) : 0));
      return v;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      MarcaSiguesTuSim.Consumir(Duenio, t, out int atk, out int crit, out int danio);
      Atacar(b, t, tirada, BonusTotal + atk, CritTotal + crit, Plano + danio);
      if (!t.Viva && !t.Retirada)
      {
        int dc = 13 + (Nivel == 4 ? 2 : 0);
        foreach (SimUnidad e in b.Rivales(Duenio).ToList())
        {
          if (b.TiradaSalvacion(e, 3, dc))
            e.AplicarBuff(new SimBuff { Nombre = "Aterrorizado", EsDebuff = true, Duracion = 2, Origen = Duenio }
              .Con(Stat.Ataque, -2).Con(Stat.APMax, -1).Con(Stat.TSMental, -2));
        }
      }
    }
  }

  /// <summary>Grito Motivador: aliados +10% daño (+5% nv2) 3 turnos y +1 Valentía; nv4a el Caballero +2 Valentía por aliado; nv4b enemigos -10% daño 1 turno.</summary>
  [ModeloDe("GritoMotivador", Hash = "8f8a911dd8ba")]
  public sealed class GritoMotivadorSim : SimHabilidad
  {
    public GritoMotivadorSim()
    {
      CostoAP = 2; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      CooldownMax = Nivel >= 3 ? 3 : 4;
    }

    public override bool RequiereObjetivo => false;

    List<SimUnidad> Todos(SimBatalla b)
    {
      var l = b.Aliados(Duenio).ToList();
      if (Nivel == 5) l.AddRange(b.Rivales(Duenio));
      return l;
    }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      double v = 0;
      foreach (SimUnidad a in b.Aliados(Duenio))
      {
        if (a.TieneBuff("Grito Motivador")) continue;
        v += 3.0 * (1 + 0.5 * (a.EsHeroe ? 1 : 0));
        if (a != Duenio && a.EsHeroe && a.Valentia < a.Get(Stat.ValMax)) v += 1.5;
      }

      if (b.Ronda >= 2) v *= 1.0; else v *= 1.2;
      return v - 3;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      foreach (SimUnidad t in Todos(b)) AplicarEfectos(b, t, tirada);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (t.Lado == Duenio.Lado)
      {
        if (t != Duenio) b.SumarValentia(t, 1);
        if (Nivel == 4) b.SumarValentia(Duenio, 2);
        t.RemoverBuff("Grito Motivador");
        t.AplicarBuff(new SimBuff { Nombre = "Grito Motivador", Duracion = 3, Origen = Duenio }.Con(Stat.DanioPct, Nivel > 1 ? 15 : 10));
      }
      else if (Nivel == 5)
      {
        t.RemoverBuff("Grito Desmotivador");
        t.AplicarBuff(new SimBuff { Nombre = "Grito Desmotivador", EsDebuff = true, Duracion = 1, Origen = Duenio }.Con(Stat.DanioPct, -10));
      }
    }
  }

  /// <summary>Hombro con Hombro: él y los aliados arriba/abajo en su columna: +2 def (+1 nv2), +2 ataque (+1 nv3), 3 turnos; nv4a invulnerable 1; nv4b +1 PA máx.</summary>
  [ModeloDe("HombroConHombro", Hash = "62717946c689")]
  public sealed class HombroConHombroSim : SimHabilidad
  {
    public HombroConHombroSim()
    {
      CostoAP = 2; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    List<SimUnidad> Afect(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(x => x.PosX == Duenio.PosX && Math.Abs(x.PosY - Duenio.PosY) <= 1).ToList();
    }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      int n = Afect(b).Count(x => !x.TieneBuff("Hombro Con Hombro"));
      if (n == 0) return 0;
      bool hayRivalesCerca = b.Rivales(Duenio).Any();
      return hayRivalesCerca ? n * 3.5 - 2.5 : 0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      foreach (SimUnidad t in Afect(b)) AplicarEfectos(b, t, tirada);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var buff = new SimBuff { Nombre = "Hombro Con Hombro", Duracion = 3, Origen = Duenio }
        .Con(Stat.Defensa, 2 + (Nivel > 1 ? 1 : 0)).Con(Stat.Ataque, 2 + (Nivel > 2 ? 1 : 0));
      if (Nivel == 5) buff.Con(Stat.APMax, 1);
      t.RemoverBuff("Hombro Con Hombro");
      t.AplicarBuff(buff);
      if (Nivel == 4) t.Invulnerable += 1;
    }
  }

  /// <summary>Postura Defensiva: 1 PA y termina el turno. +1 def (+1 nv2, +1 ataque nv3) 2 turnos y reacción: contraataca con Corte Vertical a quien falle un melee (2 veces nv4b).</summary>
  [ModeloDe("PosturaDefensiva", Hash = "0ea654d495d2")]
  public sealed class PosturaDefensivaSim : SimHabilidad
  {
    public PosturaDefensivaSim()
    {
      CostoAP = 1; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      // Vale la pena cuando le sobra poco PA y hay enemigos melee que lo pueden atacar.
      int melee = b.Rivales(Duenio).Count(e => e.Habilidades.Any(h => h.EsHostil && h.EsMelee && !h.EsPasiva));
      if (melee == 0) return 0;
      double ap = Duenio.AP;
      if (ap > 2) return 0;
      return 1.5 + Math.Min(3, melee) * 1.2;
    }

    public override bool Usar(SimBatalla b, SimUnidad objetivo)
    {
      if (!base.Usar(b, Duenio)) return false;
      Duenio.AP = 0; // BattleManager.TerminarTurno
      return true;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      AplicarEfectos(b, Duenio, tirada);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var buff = new SimBuff { Nombre = "Postura Defensiva", Duracion = 2, Origen = Duenio }.Con(Stat.Defensa, 1 + (Nivel > 1 ? 1 : 0));
      if (Nivel > 2) buff.Con(Stat.Ataque, 1);
      t.RemoverBuff("Postura Defensiva");
      t.AplicarBuff(buff);
      t.Habilidades.RemoveAll(x => x is ReaccionPosturaDefensivaSim);
      var r = new ReaccionPosturaDefensivaSim { Duenio = t, Batalla = b, Nivel = Nivel, Tipo = "ReaccionPosturaDefensiva" };
      r.D = new DatosHabilidad { Tipo = r.Tipo, Base = "Reaccion" };
      r.Usos = Nivel == 5 ? 2 : 1;
      t.Habilidades.Add(r);
    }
  }

  /// <summary>Reacción no permanente: se va al empezar su próximo turno o al gastar los usos.</summary>
  [ModeloDe("ReaccionPosturaDefensiva", Hash = "46b02cc967e7")]
  public sealed class ReaccionPosturaDefensivaSim : SimHabilidad
  {
    public int Usos = 1;
    public override bool EsPasiva => true;

    public override void AlIniciarTurnoDuenio()
    {
      Duenio.Habilidades.Remove(this);
    }

    public override void AlSerFalladoMelee(SimBatalla b, SimUnidad atacante)
    {
      if (Usos <= 0 || atacante == null || !atacante.Viva) return;
      var cv = Duenio.Habilidades.OfType<CorteVerticalSim>().FirstOrDefault();
      if (cv == null) return;
      atacante.AP = 0;
      b.L(Duenio + " contraataca (Postura Defensiva) a " + atacante);
      cv.Contraataque(b, atacante);
      Usos--;
      if (Usos == 0) Duenio.Habilidades.Remove(this);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Primeros Auxilios: gasta todo el PA; cura 5 + 1d8 por PA (1d12 desde nv2), quita sangrado y veneno. 2 usos por batalla (3 desde nv3).</summary>
  [ModeloDe("PrimerosAuxilios", Hash = "58378a085ea2")]
  public sealed class PrimerosAuxiliosSim : SimHabilidad
  {
    int usos = 2;
    int curacionBase = 5;

    public PrimerosAuxiliosSim()
    {
      CostoAP = 0; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      usos = D.I("usosBatalla", 2) + (Nivel > 2 ? 1 : 0);
      curacionBase = D.I("CuracionBase", curacionBase);
    }

    public override bool Disponible(SimBatalla b)
    {
      return usos > 0 && Duenio.AP >= 1 && base.Disponible(b);
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(x => Math.Abs(x.PosX - Duenio.PosX) <= 1 && Math.Abs(x.PosY - Duenio.PosY) <= 1).ToList();
    }

    double CuraMedia => curacionBase + (int)Duenio.AP * (Nivel == 1 ? 4.5 : 6.5);

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      double falta = t.HPMax - t.HP;
      double util = Math.Min(falta, CuraMedia) + Math.Max(0, t.Sangrado) * 3 + Math.Max(0, t.Veneno) * 2;
      if (t.HP / Math.Max(1, t.HPMax) > 0.5 && t.Sangrado <= 0 && t.Veneno <= 0) return 0;
      // Compite con atacar: usa todo el PA, así que se compara con lo que podría hacer con él.
      return util * 1.1 - Duenio.AP * 2.5;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int apUsados = (int)Duenio.AP;
      double cura = curacionBase;
      for (int i = 0; i < apUsados; i++) cura += b.Rng.Rango(1, Nivel == 1 ? 9 : 13);
      Duenio.AP = 0;
      if (t.Sangrado > 0) t.Sangrado = 0;
      if (t.Veneno > 0) t.Veneno = 0;
      b.Curar(t, cura, false, Duenio);
      usos--;
    }
  }

  /// <summary>Sigues Tú: marca a un enemigo 3 turnos para Corte Vertical / Partir; TS Mental 10 o Amedrentado (-2 ataque, 2 turnos; nv4a sin TS, nv4b 4 turnos).</summary>
  [ModeloDe("SiguesTu", Hash = "ae43d952325b")]
  public sealed class SiguesTuSim : SimHabilidad
  {
    public SiguesTuSim()
    {
      CostoAP = 1; CooldownMax = 3; EsMelee = false; EsHostil = true;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Rivales(Duenio).Where(t => t.Escondido <= 0).ToList();
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      // Solo si después puede pegarle con Corte Vertical o Partir este turno.
      if (Duenio.AP - CostoAP < 3) return 0;
      bool alcanzable = Duenio.Habilidades.Any(h => (h is CorteVerticalSim || h is PartirSim) && h.CooldownActual == 0 && h.Objetivos(b).Contains(t));
      if (!alcanzable) return 0;
      return 4 + Math.Min(t.HP, 10) * 0.3;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      t.Buffs.RemoveAll(x => x.Nombre == MarcaSiguesTuSim.Nombre && x.Origen == Duenio);
      t.AplicarBuff(new SimBuff { Nombre = MarcaSiguesTuSim.Nombre, Duracion = 3, Origen = Duenio, Stackeable = true });
      int dc = 10 + (Nivel == 4 ? 100 : 0);
      int dur = 2 + (Nivel == 5 ? 2 : 0);
      if (b.TiradaSalvacion(t, 3, dc))
      {
        t.RemoverBuff("Amedrentado");
        t.AplicarBuff(new SimBuff { Nombre = "Amedrentado", EsDebuff = true, Duracion = dur, Origen = Duenio }.Con(Stat.Ataque, -2));
      }
    }
  }

  // ---------- Pasivas de ClaseCaballero ----------

  /// <summary>Acorazado: el golpe tiene que hacer más daño para reducir la armadura (6/7/8/10; 4b: 8 y no baja de la mitad).</summary>
  [PasivaDeClase(1, Script = "ClaseCaballero", Hash = "8462e28c0230")]
  public sealed class AcorazadoSim : SimHabilidad
  {
    public override bool EsPasiva => true;

    public override bool? DecidirReduccionArmadura(double f)
    {
      int n = (int)Duenio.Datos.S("PASIVA_Acorazado");
      switch (n)
      {
        case 1: return f > 5;
        case 2: return f > 6;
        case 3: return f > 7;
        case 4: return f > 9;
        case 5: return f > 7 && Duenio.ArmaduraActual() > Duenio.Get(Stat.Armadura) / 2;
        default: return null;
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Determinación: +5% daño por Valentía al empezar el turno (+2% nv4b); mejora Motivado (nv2) y Euforia (nv3); nv4a empieza con 5 de Valentía.</summary>
  [PasivaDeClase(1, Script = "ClaseCaballero", Hash = "8462e28c0230")]
  public sealed class DeterminacionSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    int N => (int)Duenio.Datos.S("PASIVA_Determinacion");

    public override void AlEmpezarBatalla()
    {
      if (N == 4) Batalla.SumarValentia(Duenio, 5 - (int)Duenio.Valentia);
    }

    public override void AlIniciarTurnoDuenio()
    {
      Duenio.RemoverBuff("Determinación");
      if (N > 0 && Duenio.Valentia > 0)
      {
        double pct = 5 * Duenio.Valentia + (N == 5 ? 2 * Duenio.Valentia : 0);
        Duenio.AplicarBuff(new SimBuff { Nombre = "Determinación", Duracion = 1 }.Con(Stat.DanioPct, pct));
      }
    }

    public override void ModificarBuffValentia(SimBuff b)
    {
      if (b.Nombre == "Motivado" && N > 1) b.Con(Stat.TSMental, 1).Con(Stat.TSFortaleza, 1).Con(Stat.TSReflejos, 1);
      if (b.Nombre == "Euforia" && N > 2) b.Con(Stat.Ataque, 1);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Implacable: +2 Valentía máx (+1 en 4a con 2 cargas). Al llegar al máximo: +3 Fuerza, +2 PA máx, +20% daño, +3 TS Mental, 2 turnos (mejoras por nivel).</summary>
  [PasivaDeClase(1, Script = "ClaseCaballero", Hash = "8462e28c0230")]
  public sealed class ImplacableSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    int cargas;
    int N => (int)Duenio.Datos.S("PASIVA_Implacable");

    public override void AlEmpezarBatalla()
    {
      if (N <= 0) return;
      if (N != 4) { cargas = 1; Duenio.Sumar(Stat.ValMax, 2); }
      else { cargas = 2; Duenio.Sumar(Stat.ValMax, 1); }
    }

    public override void AlCambiarValentia(double antes, double despues)
    {
      if (N <= 0 || cargas <= 0 || despues < Duenio.Get(Stat.ValMax) || Duenio.TieneBuff("Implacable")) return;
      cargas--;
      var b = new SimBuff { Nombre = "Implacable", Duracion = 2 + (N == 5 ? 1 : 0) }
        .Con(Stat.Fuerza, 3 + (N > 1 ? 1 : 0)).Con(Stat.APMax, 2).Con(Stat.DanioPct, 20).Con(Stat.TSMental, 3);
      if (N > 1) b.Con(Stat.TSFortaleza, 2);
      if (N > 2) b.Con(Stat.CritDado, 1);
      Duenio.AplicarBuff(b);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
