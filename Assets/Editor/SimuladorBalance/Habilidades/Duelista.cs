// Simulador de balance - El Aliento Negro
// Duelista (IDClase 6). Ataques con atributo mixto = ceil((Fuerza + Agilidad) / 2).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class DuelistaSim
  {
    public static int NivelPasiva(SimUnidad u, string campo) { return (int)u.Datos.S(campo); }

    /// <summary>ClaseDuelista.ObtenerBonusDanioPorcentajeDanzaDelEstoque: +25% (+5 nv3) contra objetivos con vida &lt;= 20% (25% nv2).</summary>
    public static double BonusDanza(SimUnidad d, SimUnidad t)
    {
      int n = NivelPasiva(d, "PASIVA_DanzaDelEstoque");
      if (n <= 0 || t == null || !t.Viva || t.HPMax <= 0) return 0;
      double umbral = 0.20 + (n > 1 ? 0.05 : 0);
      return t.HP <= t.HPMax * umbral ? 25 + (n > 2 ? 5 : 0) : 0;
    }

    public static void AplicarTambaleando(SimUnidad u, int duracion)
    {
      if (u.TieneBuff("Tambaleando")) return;
      u.AplicarBuff(new SimBuff { Nombre = "Tambaleando", EsDebuff = true, Duracion = duracion }.Con(Stat.APMax, -1).Con(Stat.Defensa, -2));
      if (u.AP > u.APMax) u.AP = Math.Floor(u.APMax);
    }

    public static void AplicarProvocado(SimUnidad t, SimUnidad origen, int dur)
    {
      t.RemoverBuff("Provocado");
      t.AplicarBuff(new SimBuff { Nombre = "Provocado", EsDebuff = true, Duracion = dur, Origen = origen });
    }
  }

  public abstract class AtaqueDuelista : AtaqueHeroe
  {
    protected override double Atributo() { return Math.Ceiling((Duenio.Get(Stat.Fuerza) + Duenio.Get(Stat.Agilidad)) / 2.0); }
    protected override double PctContra(SimUnidad t) { return DuelistaSim.BonusDanza(Duenio, t); }
  }

  /// <summary>Estocada: melee, 1d8 + mixto, penetración 2. También es el golpe de Riposte y Presencia Provocadora.</summary>
  [ModeloDe("Estocada", Hash = "277e104207e1")]
  public sealed class EstocadaSim : AtaqueDuelista
  {
    public EstocadaSim()
    {
      CostoAP = 3; Esforzable = 1; EsMelee = true; Alcance = 1; Ancho = 1; Dados = 1; Caras = 8; TipoDanio = 2; Penetracion = 2;
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 0); }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 0); }

    /// <summary>Estocada.EjecutarRiposteContra: tirada nueva, la pifia no quita PA.</summary>
    public void Contraataque(SimBatalla b, SimUnidad t, int bonusAtaque, int bonusDanio)
    {
      if (t == null || !t.Viva || b.ResisteMagia(this, t)) return;
      PifiaValentiaAplicadaEnUso = false;
      PifiaDejaSinAP = false;
      try { Atacar(b, t, b.D20(Duenio), Bonus + bonusAtaque, CritHab, bonusDanio); }
      finally { PifiaDejaSinAP = true; PifiaValentiaAplicadaEnUso = false; }
    }
  }

  /// <summary>A Fondo: casilla en su fila + las dos diagonales de atrás. 1d10 + plano (5 nv2) sin atributo; si daña, TS Fortaleza 12 o Sangrado 3 (5 en 4a).</summary>
  [ModeloDe("AFondo", Hash = "42367803716f")]
  public sealed class AFondoSim : AtaqueDuelista
  {
    int plano = 3, dc = 12, sangrado = 3;

    public AFondoSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 2; EsMelee = true; Alcance = 1; Ancho = 0; Bonus = 2; Dados = 1; Caras = 10; TipoDanio = 2; SumaAtributoAlDanio = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      plano = D.I("bonusDanioPlano", Nivel > 1 ? 5 : 3);
      dc = D.I("dcFortitud", 12);
      sangrado = D.I("sangradoAplicado", Nivel == 4 ? 5 : 3);
      Penetracion = D.I("penetracionArmadura", Nivel > 2 ? 2 : 1);
      CritHab = D.I("criticoRangoHab", Nivel == 5 ? 1 : 0);
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad t)
    {
      return b.Vivas(t.Lado).Where(x => (x.PosX == t.PosX && x.PosY == t.PosY) || (x.PosX == t.PosX - 1 && Math.Abs(x.PosY - t.PosY) == 1)).ToList();
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return Afectados(b, t).Sum(x => ValorAtaque(b, x, Bonus, CritHab, plano) + 2); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double hp = t.HP;
      int r = Atacar(b, t, tirada, Bonus, CritHab, plano);
      if (r > 0 && t.Viva && t.HP < hp && b.TiradaSalvacion(t, 1, dc)) b.AplicarEstado(t, EstadoSim.Sangrado, sangrado, Duenio);
    }
  }

  /// <summary>Punta Hiriente: 1d10 + 2 sin atributo, penetración 5 (8 en 4a). Si impacta: Provocado 2 turnos; TS Fortaleza 7+Agilidad (+1 nv3) o Adolorido (-10% daño, -2 ataque) 2 turnos (3 en 4b).</summary>
  [ModeloDe("PuntaHiriente", Hash = "f240e76884bb")]
  public sealed class PuntaHirienteSim : AtaqueDuelista
  {
    public PuntaHirienteSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 5; EsMelee = true; Alcance = 1; Ancho = 1; Bonus = 1; Dados = 1; Caras = 10; TipoDanio = 2; SumaAtributoAlDanio = false; Penetracion = 5;
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 2) + (t.Provocador() == null ? 3 : 0); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = Atacar(b, t, tirada, Bonus, CritHab, 2);
      if (r <= 0 || !t.Viva) return;
      DuelistaSim.AplicarProvocado(t, Duenio, 2);
      int dc = 7 + (int)Math.Round(Duenio.Get(Stat.Agilidad)) + (Nivel > 2 ? 1 : 0);
      if (b.TiradaSalvacion(t, 1, dc))
      {
        t.RemoverBuff("Adolorido");
        t.AplicarBuff(new SimBuff { Nombre = "Adolorido", EsDebuff = true, Duracion = Nivel == 5 ? 3 : 2, Origen = Duenio }.Con(Stat.DanioPct, -10).Con(Stat.Ataque, -2));
      }
    }
  }

  /// <summary>Carga de Estoque: avanza al frente de su fila (+2 ataque y +3 daño por casilla, +2 en 4b) y golpea a todos los enemigos de la fila: 1d8 + 5 (+3 nv2) + Agilidad.</summary>
  [ModeloDe("CargaDeEstoque", Hash = "293f709cbbee")]
  public sealed class CargaDeEstoqueSim : AtaqueDuelista
  {
    int avance;
    int porCasillaAtk = 2, porCasillaDanio = 3, baseDanio = 5;

    public CargaDeEstoqueSim()
    {
      CostoAP = 4; Esforzable = 1; CooldownMax = 2; EsMelee = true; Alcance = 7; Ancho = 0; Dados = 1; Caras = 8; TipoDanio = 2; Atr = Stat.Agilidad;
    }

    public override void Configurar()
    {
      base.Configurar();
      Bonus = D.I("bonusAtaqueBase", 0);
      porCasillaAtk = D.I("bonusAtaquePorCasilla", 2);
      porCasillaDanio = D.I("bonusDanioPorCasilla", 3) + D.I("bonusDanioPorCasillaNivel5", Nivel == 5 ? 2 : 0);
      baseDanio = D.I("bonusDanioBase", 5) + D.I("bonusDanioNivel2", Nivel > 1 ? 3 : 0);
    }

    protected override double Atributo() { return Duenio.Get(Stat.Agilidad); }

    List<SimUnidad> Fila(SimBatalla b) { return b.Rivales(Duenio).Where(x => x.PosY == Duenio.PosY && x.Escondido <= 0).ToList(); }

    bool PuedeAvanzar(SimBatalla b)
    {
      if (Duenio.Inmovil > 0 && Duenio.PosX < 3) return false;
      for (int x = Duenio.PosX + 1; x <= 3; x++)
      {
        SimUnidad o = b.En(Duenio.Lado, x, Duenio.PosY);
        if (o != null && o.Lado != Duenio.Lado) return false;
      }

      return true;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      var f = Fila(b);
      return f.Count > 0 && PuedeAvanzar(b) ? new List<SimUnidad> { f[0] } : new List<SimUnidad>();
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad t) { return Fila(b); }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int a = 3 - Duenio.PosX;
      return Fila(b).Sum(x => ValorAtaque(b, x, Bonus + porCasillaAtk * a, CritHab, baseDanio + porCasillaDanio * a)) - (a > 0 ? 1 : 0);
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      avance = Math.Max(0, 3 - Duenio.PosX);
      if (avance > 0)
      {
        SimUnidad aliado = b.En(Duenio.Lado, 3, Duenio.PosY);
        if (aliado != null) b.Intercambiar(Duenio, aliado);
        else b.MoverConEfectos(Duenio, 3, Duenio.PosY);
      }

      bool melee = EsMelee;
      EsMelee = false;   // el juego resuelve la pasada como no melee
      try { base.Resolver(b, objetivo, tirada); }
      finally { EsMelee = melee; }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      Atacar(b, t, tirada, Bonus + porCasillaAtk * avance, CritHab, baseDanio + porCasillaDanio * avance);
    }
  }

  /// <summary>En Garde: 3 turnos +15% daño (+5 nv3), +1 crítico, +2 ataque y +2 Evasión (+1 nv2). Se pierde al recibir daño.</summary>
  [ModeloDe("EnGarde", Hash = "02a9907ed737")]
  public sealed class EnGardeSim : SimHabilidad
  {
    public EnGardeSim()
    {
      CostoAP = 1; CooldownMax = 5; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      if (Duenio.TieneBuff("En Garde")) return 0;
      bool ataca = Duenio.Habilidades.OfType<AtaqueDuelista>().Any(h => h.CooldownActual == 0 && h.Objetivos(b).Count > 0);
      return ataca && Duenio.AP >= 4 ? 5 : 1.5;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada) { AplicarEfectos(b, Duenio, tirada); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      t.RemoverBuff("En Garde");
      int ev = 2 + (Nivel > 1 ? 1 : 0);
      var buff = new SimBuff { Nombre = "En Garde", Duracion = 3 }.Con(Stat.DanioPct, 15 + (Nivel > 2 ? 5 : 0)).Con(Stat.CritDado, 1).Con(Stat.Ataque, 2);
      t.Evasion += ev;
      buff.AlRemover = u => u.Evasion = Math.Max(0, u.Evasion - ev);
      t.AplicarBuff(buff);
    }
  }

  /// <summary>Riposte: reacción hasta su turno: al esquivar un melee contraataca con Estocada (-1 ataque, 0 nv3; -2 daño), 1 uso (2 en 4b); intercepta golpes melee a aliados adyacentes (+2 def, +3 nv2). Se cancela al recibir daño (4a: gasta un uso). Termina el turno.</summary>
  [ModeloDe("Riposte", Hash = "7cbc41a5de6e")]
  public sealed class RiposteSim : SimHabilidad
  {
    public RiposteSim()
    {
      CostoAP = 2; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      int melee = b.Rivales(Duenio).Count(e => e.Habilidades.Any(h => h.EsHostil && h.EsMelee && !h.EsPasiva));
      if (melee == 0 || Duenio.AP > 2) return 0;
      return 2 + Math.Min(3, melee);
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Duenio.Habilidades.RemoveAll(h => h is ReaccionRiposteSim);
      var r = new ReaccionRiposteSim { Duenio = Duenio, Batalla = b, Nivel = Nivel, Tipo = "ReaccionRiposte", Usos = Nivel == 5 ? 2 : 1 };
      r.D = new DatosHabilidad { Tipo = r.Tipo, Base = "Reaccion" };
      Duenio.Habilidades.Add(r);
      Duenio.AP = 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  [ModeloDe("ReaccionRiposte", Hash = "3544d24f5cae")]
  public sealed class ReaccionRiposteSim : SimHabilidad
  {
    public int Usos = 1;
    bool interceptando;
    public override bool EsPasiva => true;

    public override void AlIniciarTurnoDuenio() { Duenio.Habilidades.Remove(this); }

    public override void AlSerFalladoMelee(SimBatalla b, SimUnidad atacante)
    {
      if (Usos <= 0 || atacante == null || !atacante.Viva) return;
      atacante.AP = 0;
      Duenio.Habilidades.OfType<EstocadaSim>().FirstOrDefault()?.Contraataque(b, atacante, -1 + (Nivel > 2 ? 1 : 0), -2);
      Consumir();
    }

    public override void AlRecibirDanio(SimUnidad causante, int danio, int tipo)
    {
      if (Nivel != 4) { Duenio.Habilidades.Remove(this); return; }
      if (interceptando) Consumir();
      interceptando = false;
    }

    void Consumir()
    {
      interceptando = false;
      if (--Usos <= 0) Duenio.Habilidades.Remove(this);
    }

    public override bool PuedeInterceptar(SimBatalla b, SimUnidad protegido, SimUnidad atacante)
    {
      if (Usos <= 0 || !Duenio.Viva || protegido == Duenio || protegido.Lado != Duenio.Lado || atacante.Lado == Duenio.Lado) return false;
      if (protegido.Inmovil > 0 || Duenio.Inmovil > 0 || Duenio.Grande || protegido.Grande) return false;
      int dx = Math.Abs(Duenio.PosX - protegido.PosX), dy = Math.Abs(Duenio.PosY - protegido.PosY);
      return dx <= 1 && dy <= 1;
    }

    public override int BonoDefensaIntercepcion() { return Nivel > 1 ? 3 : 2; }
    public override void AlInterceptar() { interceptando = true; }
    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Presencia Provocadora: enemigos TS Mental 13 (+1 nv2) o Provocado y Distraído (-2 def, -3 armadura, -4 nv3) 2 turnos; hasta su turno contraataca cada melee esquivado. Termina el turno.</summary>
  [ModeloDe("PresenciaProvocadora", Hash = "8cda6d5f5f34")]
  public sealed class PresenciaProvocadoraSim : SimHabilidad
  {
    public PresenciaProvocadoraSim()
    {
      CostoAP = 3; Esforzable = 1; CooldownMax = 7; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      CostoAP = Nivel == 5 ? 2 : 3;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      int n = b.Rivales(Duenio).Count(e => e.Provocador() == null);
      if (n < 2 || Duenio.HP < Duenio.HPMax * 0.45) return 0;
      return n * 2.5 - 2;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Duenio.Habilidades.RemoveAll(h => h is ReaccionPresenciaSim);
      var r = new ReaccionPresenciaSim { Duenio = Duenio, Batalla = b, Nivel = Nivel, Tipo = "ReaccionPresenciaProvocadora" };
      r.D = new DatosHabilidad { Tipo = r.Tipo, Base = "Reaccion" };
      Duenio.Habilidades.Add(r);
      int dc = 13 + (Nivel > 1 ? 1 : 0);
      foreach (SimUnidad e in b.Rivales(Duenio).ToList())
      {
        if (!b.TiradaSalvacion(e, 3, dc)) continue;
        DuelistaSim.AplicarProvocado(e, Duenio, 2);
        e.AplicarBuff(new SimBuff { Nombre = "Distraído", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Defensa, -2).Con(Stat.Armadura, Nivel > 2 ? -4 : -3));
      }

      Duenio.AP = 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  [ModeloDe("ReaccionPresenciaProvocadora", Hash = "ec5da29de646")]
  public sealed class ReaccionPresenciaSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    public override void AlIniciarTurnoDuenio() { Duenio.Habilidades.Remove(this); }

    public override void AlSerFalladoMelee(SimBatalla b, SimUnidad atacante)
    {
      if (atacante == null || !atacante.Viva) return;
      atacante.AP = 0;
      Duenio.Habilidades.OfType<EstocadaSim>().FirstOrDefault()?.Contraataque(b, atacante, Nivel == 4 ? 0 : -1, Nivel == 4 ? 0 : -2);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Recuperar Aire: solo desde la columna de atrás. +3 PA máx y -4 def (-3 nv2) 2 turnos, cura 3d10 (4d10 nv3), +1 Valentía (+2 en 4b). Termina el turno.</summary>
  [ModeloDe("RecuperarAire", Hash = "8f2044fe0a1d")]
  public sealed class RecuperarAireSim : SimHabilidad
  {
    public RecuperarAireSim()
    {
      CostoAP = 2; CooldownMax = 5; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;
    public override bool Disponible(SimBatalla b) { return Duenio.PosX == 1 && base.Disponible(b); }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      double falta = Duenio.HPMax - Duenio.HP;
      return falta > 12 ? Math.Min(falta, Nivel > 2 ? 22 : 16.5) * 0.8 + 3 : 0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Duenio.RemoverBuff("Recuperando Aire");
      Duenio.AplicarBuff(new SimBuff { Nombre = "Recuperando Aire", Duracion = 2 }.Con(Stat.APMax, 3).Con(Stat.Defensa, Nivel > 1 ? -3 : -4));
      b.Curar(Duenio, b.Rng.Dados(Nivel > 2 ? 4 : 3, 10), false, Duenio);
      b.SumarValentia(Duenio, Nivel == 5 ? 2 : 1);
      Duenio.AP = 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  // ---------- Pasivas de ClaseDuelista ----------

  /// <summary>Postura Demandante (debilidad): una vez por turno, si un golpe supera el 20% de su vida máx (5% con En Garde, 10% En Garde 4a), Tambaleando. En Garde se pierde al recibir daño. Ataques Reveladores, Danza del Estoque y Evasión Maestra.</summary>
  [PasivaDeClase(6, Script = "ClaseDuelista", Hash = "426444a214d3")]
  public sealed class ClaseDuelistaSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    bool posturaUsada;
    int evasionesTurno;

    public override void AlIniciarTurnoDuenio()
    {
      posturaUsada = false;
      evasionesTurno = 0;
    }

    public override void AlRecibirDanio(SimUnidad causante, int danio, int tipo)
    {
      bool enGarde = Duenio.TieneBuff("En Garde");
      if (enGarde) Duenio.RemoverBuff("En Garde");
      if (posturaUsada || !Duenio.Viva) return;
      int nivEG = Duenio.Habilidades.OfType<EnGardeSim>().FirstOrDefault()?.Nivel ?? 1;
      double pct = !enGarde ? 0.2 : nivEG == 4 ? 0.10 : 0.05;
      if (danio > Duenio.HPMax * pct)
      {
        posturaUsada = true;
        DuelistaSim.AplicarTambaleando(Duenio, Batalla.Activa == Duenio ? 2 : 1);
      }
    }

    public override void AlHacerDanio(SimUnidad victima, int danio, int tipo, SimHabilidad hab)
    {
      int n = DuelistaSim.NivelPasiva(Duenio, "PASIVA_AtaquesReveladores");
      if (n <= 0 || victima == null || !victima.Viva || victima.Lado == Duenio.Lado) return;
      victima.AplicarBuff(new SimBuff { Nombre = "Vulnerabilidad Expuesta", EsDebuff = true, Stackeable = true, Duracion = n == 5 ? 3 : 2, Origen = Duenio }
        .Con(Stat.CritDadoRecibido, 1 + (n > 2 ? 1 : 0)).Con(Stat.AumentoCritRecibidoPct, (n > 1 ? 10 : 0) + (n == 4 ? 15 : 0)));
    }

    public override void AlMorirUnidad(SimUnidad muerta, SimUnidad causante)
    {
      int n = DuelistaSim.NivelPasiva(Duenio, "PASIVA_DanzaDelEstoque");
      if (n <= 0 || causante != Duenio || Batalla.Activa != Duenio || muerta.Lado == Duenio.Lado) return;
      Duenio.AP += n == 4 ? 4 : 3;
      var bf = new SimBuff { Nombre = "Danzando", Duracion = 1, Stackeable = true }.Con(Stat.Ataque, 1).Con(Stat.DanioPct, 15);
      if (n == 5) bf.Con(Stat.CritDado, 1);
      Duenio.AplicarBuff(bf);
    }

    public override void AlSerFalladoMelee(SimBatalla b, SimUnidad atacante)
    {
      int n = DuelistaSim.NivelPasiva(Duenio, "PASIVA_EvasionMaestra");
      if (n <= 0 || Duenio.Habilidades.Any(h => h is ReaccionRiposteSim) || Duenio.Inmovil > 0 || Duenio.EsInmovilNativo) return;
      if (evasionesTurno >= (n == 4 ? 2 : 1)) return;
      int x = Duenio.PosX - 1;
      if (x < 1) return;
      (int, int)? dest = null;
      if (b.En(Duenio.Lado, x, Duenio.PosY) == null) dest = (x, Duenio.PosY);
      else
      {
        bool inf = Duenio.PosY > 1 && b.En(Duenio.Lado, x, Duenio.PosY - 1) == null;
        bool sup = Duenio.PosY < 5 && b.En(Duenio.Lado, x, Duenio.PosY + 1) == null;
        if (inf && sup) dest = b.Rng.Rango(0, 2) == 0 ? (x, Duenio.PosY - 1) : (x, Duenio.PosY + 1);
        else if (inf) dest = (x, Duenio.PosY - 1);
        else if (sup) dest = (x, Duenio.PosY + 1);
      }

      if (dest == null) return;
      evasionesTurno++;
      b.MoverConEfectos(Duenio, dest.Value.Item1, dest.Value.Item2);
      if (atacante != null) atacante.AP = 0;
      if (n > 1) Duenio.Evasion += 1;
      if (n == 5 && atacante != null && atacante.Viva && b.TiradaSalvacion(atacante, 2, 10)) DuelistaSim.AplicarTambaleando(atacante, 1);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
  /// <summary>
  /// Pasivas de ítems (Compás Perfecto, Filo de la Medianoche): aplican un buff permanente en Awake, con guarda, así que
  /// ya vienen sumadas en las estadísticas exportadas. El modelo no hace nada; existe para la cobertura.
  /// </summary>
  [ModeloDe("CompasPerfecto", Hash = "b1d0b2ddf948")]
  [ModeloDe("MedianocheFilo", Hash = "025ba93582fd")]
  public sealed class PasivaItemEnStatsSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
