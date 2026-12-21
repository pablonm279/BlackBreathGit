// Simulador de balance - El Aliento Negro
// Explorador (IDClase 2). NIVEL de habilidad: 1-3, 4 = 4a, 5 = 4b. Flechas: 7 por batalla (ClaseExplorador).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public static class ExploradorSim
  {
    public const string Flechas = "Flechas";
    public const string Marca = "Presa Marcada";

    public static int CantFlechas(SimUnidad u) { return (int)u.Contador(Flechas); }

    public static void UsarFlecha(SimUnidad u)
    {
      u.Contadores[Flechas] = Math.Max(0, u.Contador(Flechas) - 1);
    }

    /// <summary>Nivel de la marca de Marcar Presa que puso este explorador sobre t (0 = no tiene).</summary>
    public static int NivelMarca(SimUnidad explorador, SimUnidad t)
    {
      SimBuff m = t.Buffs.FirstOrDefault(x => x.Nombre == Marca && x.Origen == explorador);
      return m == null ? 0 : m.Nivel;
    }

    /// <summary>MarcaMarcarPresa.AplicarBonosContraMarca: +4 ataque, +1 crítico, +15% daño crítico (+5% nv2, +1 crítico nv3, -2 ataque nv4a).</summary>
    public static void BonosMarca(SimUnidad explorador, SimUnidad t, ref double bonus, ref double crit, ref double pctCrit)
    {
      int n = NivelMarca(explorador, t);
      if (n <= 0) return;
      bonus += 4;
      crit += 1;
      pctCrit += 15;
      if (n > 1) pctCrit += 5;
      if (n > 2) crit += 1;
      if (n == 4) bonus -= 2;
    }
  }

  /// <summary>Base de los ataques del Explorador: aplican la marca de Marcar Presa.</summary>
  public abstract class AtaqueExplorador : AtaqueHeroe
  {
    protected bool UsaFlecha;

    protected override void Contra(SimUnidad t, ref double bonus, ref double crit, ref double pctCrit)
    {
      ExploradorSim.BonosMarca(Duenio, t, ref bonus, ref crit, ref pctCrit);
    }

    public override bool Disponible(SimBatalla b)
    {
      if (UsaFlecha && ExploradorSim.CantFlechas(Duenio) < 1) return false;
      return base.Disponible(b);
    }
  }

  /// <summary>Tiro con Arco: 1d8 + 1 + Agilidad, alcance 7 (±2 filas), gasta 1 flecha.</summary>
  [ModeloDe("TiroconArco", Hash = "9703103a252a")]
  public sealed class TiroconArcoSim : AtaqueExplorador
  {
    public TiroconArcoSim()
    {
      CostoAP = 3; Esforzable = 1; EsMelee = false; Alcance = 7; Ancho = 2; Dados = 1; Caras = 8; TipoDanio = 2; Atr = Stat.Agilidad; UsaFlecha = true;
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 1); }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      ExploradorSim.UsarFlecha(Duenio);
      base.Resolver(b, objetivo, tirada);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 1); }

    /// <summary>Disparo reactivo de Vigilancia (tirada propia + bonus, tipo de daño de la reacción).</summary>
    public void DisparoReactivo(SimBatalla b, SimUnidad t, int tiradaConBonus, int tipo)
    {
      int orig = TipoDanio;
      TipoDanio = tipo;
      PifiaValentiaAplicadaEnUso = false;
      try { Atacar(b, t, tiradaConBonus, Bonus, CritHab, 1); }
      finally { TipoDanio = orig; PifiaValentiaAplicadaEnUso = false; }
    }
  }

  /// <summary>Corte con Daga: melee, 1d6 + Fuerza.</summary>
  [ModeloDe("CorteDaga", Hash = "3fe29bff3f9f")]
  public sealed class CorteDagaSim : AtaqueExplorador
  {
    public CorteDagaSim()
    {
      CostoAP = 2; Esforzable = 1; EsMelee = true; Alcance = 1; Ancho = 1; Dados = 1; Caras = 6; TipoDanio = 2;
    }

    public override double Valor(SimBatalla b, SimUnidad t) { return ValorAtaque(b, t, Bonus, CritHab, 0); }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 0); }
  }

  /// <summary>Tiro Potente: atraviesa toda la fila enemiga. 1d10 + Agilidad + 2 (+2 nv2 tras %), penetración 2, gasta flecha (no en 4a).</summary>
  [ModeloDe("DisparoPotente", Hash = "0c12e51542d7")]
  public sealed class DisparoPotenteSim : AtaqueExplorador
  {
    public DisparoPotenteSim()
    {
      CostoAP = 4; Esforzable = 1; CooldownMax = 3; EsMelee = false; Alcance = 7; Ancho = 0; Dados = 1; Caras = 10; TipoDanio = 2; Atr = Stat.Agilidad; Penetracion = 2;
    }

    public override void Configurar()
    {
      base.Configurar();
      UsaFlecha = D.I("requiereRecurso", Nivel == 4 ? 0 : 1) > 0;
    }

    double TrasPct => Nivel > 1 ? 2 : 0;

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo)
    {
      return b.Rivales(Duenio).Where(x => x.PosY == Duenio.PosY && x.Escondido <= 0).ToList();
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      var fila = Afectados(b, null);
      return fila.Count > 0 ? new List<SimUnidad> { fila[0] } : new List<SimUnidad>();
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      return Afectados(b, t).Sum(x => ValorAtaque(b, x, Bonus, CritHab, 2, TrasPct));
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      if (UsaFlecha) ExploradorSim.UsarFlecha(Duenio);
      base.Resolver(b, objetivo, tirada);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Atacar(b, t, tirada, Bonus, CritHab, 2, TrasPct); }
  }

  /// <summary>Ráfaga: cuesta Valentía; dispara 1 flecha por cada PA (1 PA por disparo, tirada nueva); si mata pasa a otro enemigo. Termina el turno.</summary>
  [ModeloDe("Rafaga", Hash = "0d3ba3ae8d92")]
  public sealed class RafagaSim : AtaqueExplorador
  {
    public RafagaSim()
    {
      CostoAP = 0; CostoPM = 2; CooldownMax = 5; EsMelee = false; Alcance = 7; Ancho = 3; Dados = 1; Caras = 10; TipoDanio = 1; Atr = Stat.Agilidad; UsaFlecha = true;
    }

    public override bool Disponible(SimBatalla b)
    {
      return Duenio.AP >= 1 && base.Disponible(b);
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      int disparos = Math.Min((int)Duenio.AP, ExploradorSim.CantFlechas(Duenio));
      if (disparos < 2) return 0;
      double uno = ValorAtaque(b, t, Bonus, CritHab, 1);
      // Compite con gastar el PA en Tiro con Arco (3 PA): vale la pena con 4+ PA.
      return uno * disparos * 0.85 - 3;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      SimUnidad t = objetivo;
      bool primero = true;
      while (Duenio.Viva && Duenio.AP > 0 && ExploradorSim.CantFlechas(Duenio) > 0 && t != null && !b.Terminada)
      {
        Duenio.AP -= 1;
        ExploradorSim.UsarFlecha(Duenio);
        int tir = primero ? tirada : b.D20(Duenio);
        primero = false;
        if (!b.ResisteMagia(this, t)) Atacar(b, t, tir, Bonus, CritHab, 1);
        if (!t.Viva)
        {
          t = b.Rivales(Duenio).Where(x => x.Escondido <= 0).OrderBy(x => b.Rng.Rango(0, 1000)).FirstOrDefault();
        }
      }

      Duenio.AP = 0;   // BattleManager.TerminarTurno
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Marcar Presa: marca 3 turnos (bonos contra la marca); el explorador -2 Ataque 2 turnos (no en 4a).</summary>
  [ModeloDe("MarcarPresa", Hash = "104eb2108955")]
  public sealed class MarcarPresaSim : SimHabilidad
  {
    public MarcarPresaSim()
    {
      CostoAP = 1; CooldownMax = 5; EsMelee = false; EsHostil = true;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Rivales(Duenio).Where(t => t.Escondido <= 0).ToList();
    }

    public override double Valor(SimBatalla b, SimUnidad t)
    {
      if (Duenio.AP - CostoAP < 3) return 0;
      if (ExploradorSim.NivelMarca(Duenio, t) > 0) return 0;
      bool puedeAtacar = Duenio.Habilidades.OfType<AtaqueExplorador>().Any(h => h.CooldownActual == 0 && h.Objetivos(b).Contains(t) && (!(h is TiroconArcoSim) || ExploradorSim.CantFlechas(Duenio) > 0));
      if (!puedeAtacar) return 0;
      return 3 + Math.Min(t.HP, 12) * 0.25;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      t.Buffs.RemoveAll(x => x.Nombre == ExploradorSim.Marca && x.Origen == Duenio);
      t.AplicarBuff(new SimBuff { Nombre = ExploradorSim.Marca, Duracion = 3, Origen = Duenio, Stackeable = true, Nivel = Nivel });
      if (Nivel != 4)
      {
        Duenio.RemoverBuff("Marcando Presa");
        Duenio.AplicarBuff(new SimBuff { Nombre = "Marcando Presa", EsDebuff = true, Duracion = 2 }.Con(Stat.Ataque, -2));
      }
    }
  }

  /// <summary>Acechar: se esconde y gana Acechando (+2 ataque, +15% daño; +1 ataque nv2, +1 crítico nv3, +2 crítico 4a) 2 turnos. Termina el turno.</summary>
  [ModeloDe("Acechar", Hash = "99bebdcc4106")]
  public sealed class AcecharSim : SimHabilidad
  {
    public AcecharSim()
    {
      CostoAP = 1; CooldownMax = 4; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      // Conviene si este turno no puede atacar (sin flechas / sin alcance) o le queda poco PA.
      bool puedeAtacar = Duenio.Habilidades.OfType<AtaqueExplorador>().Any(h => h.Disponible(b) && h.Objetivos(b).Count > 0);
      if (puedeAtacar && Duenio.AP >= 3) return 0;
      return Duenio.TieneBuff("Acechando") ? 0 : 4;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada) { AplicarEfectos(b, Duenio, tirada); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var buff = new SimBuff { Nombre = "Acechando", Duracion = 2 }.Con(Stat.Ataque, 2 + (Nivel > 1 ? 1 : 0)).Con(Stat.DanioPct, 15);
      if (Nivel > 2) buff.Con(Stat.CritDado, 1 + (Nivel == 4 ? 2 : 0));
      t.RemoverBuff("Acechando");
      t.AplicarBuff(buff);
      t.Escondido = 1;
      Duenio.AP = 0;
    }
  }

  /// <summary>Fogata: trampa en una casilla propia adyacente, 4 turnos (5 nv2). Al empezar el turno junto a ella: Flechas de Fuego (+1d6 fuego, +3 caras 4a).</summary>
  [ModeloDe("Fogata", Hash = "0fb8de7be1a5")]
  public sealed class FogataSim : SimHabilidad
  {
    public FogataSim()
    {
      CostoAP = 5; Esforzable = 2; CooldownMax = 7; EsMelee = false; EsHostil = false;
    }

    public override bool RequiereObjetivo => false;

    (int, int)? Casilla(SimBatalla b)
    {
      for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
        {
          int x = Duenio.PosX + dx, y = Duenio.PosY + dy;
          if ((dx == 0 && dy == 0) || x < 1 || x > 3 || y < 1 || y > 5) continue;
          if (b.En(Duenio.Lado, x, y) == null) return (x, y);
        }

      return null;
    }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      if (b.Trampas.Any(t => t.Nombre == "Fogata" && t.Creador == Duenio) || Casilla(b) == null) return 0;
      if (ExploradorSim.CantFlechas(Duenio) < 2) return 0;
      int enemigos = b.Rivales(Duenio).Count();
      return enemigos >= 3 && b.Ronda <= 3 ? 5 : 0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      var c = Casilla(b);
      if (c == null) return;
      b.ColocarTrampa(new SimTrampa { Nombre = "Fogata", Lado = Duenio.Lado, X = c.Value.Item1, Y = c.Value.Item2, Creador = Duenio, Usos = 3 + (Nivel > 1 ? 1 : 0), Duracion = 4 + (Nivel > 1 ? 1 : 0), SoloRivales = false, Persistente = true,
        Efecto = u => b.RecibirDanio(u, b.Rng.Rango(1, 4), 4, false, null, null, sinBonusElemental: true) });
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Improvisar Flechas: gasta todo el PA; flechas = 1 + PA (+1 nv2, +1 4a). Flechas Preparadas 2 turnos: +1 crítico, +1 penetración (+1 crítico nv3, +15% daño 4b). 2 usos.</summary>
  [ModeloDe("ImprovisarFlechas", Hash = "590130934277")]
  public sealed class ImprovisarFlechasSim : SimHabilidad
  {
    int usos = 2;

    public ImprovisarFlechasSim()
    {
      CostoAP = 0; CooldownMax = 1; EsMelee = false; EsHostil = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      usos = D.I("usosBatalla", 2);
    }

    public override bool RequiereObjetivo => false;

    public override bool Disponible(SimBatalla b) { return usos > 0 && base.Disponible(b); }

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      int f = ExploradorSim.CantFlechas(Duenio);
      if (f >= 2) return 0;
      bool melee = Duenio.Habilidades.OfType<CorteDagaSim>().Any(h => h.Objetivos(b).Count > 0);
      return melee && f == 1 ? 1 : 6;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      int ap = (int)Duenio.AP;
      int nuevas = 1 + ap + (Nivel > 1 ? 1 : 0) + (Nivel == 4 ? 1 : 0);
      Duenio.SumarContador(ExploradorSim.Flechas, nuevas);
      Duenio.AP = 0;
      var buff = new SimBuff { Nombre = "Flechas Preparadas", Duracion = 2 }.Con(Stat.CritDado, 1 + (Nivel > 2 ? 1 : 0)).Con(Stat.PenetracionArmadura, 1);
      if (Nivel == 5) buff.Con(Stat.DanioPct, 15);
      Duenio.RemoverBuff("Flechas Preparadas");
      Duenio.AplicarBuff(buff);
      usos--;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  /// <summary>Vigilancia: vigila una casilla enemiga y sus vecinas vacías (radio 2 en 4a) hasta su próximo turno; 2 disparos (3 en 4b) con Tiro con Arco (+1 tirada nv2, +1 nv3) al que entre. Termina el turno.</summary>
  [ModeloDe("Vigilancia", Hash = "22780eca52f1")]
  public sealed class VigilanciaSim : SimHabilidad
  {
    int disparos;
    int tipo = 1;

    public VigilanciaSim()
    {
      CostoAP = 2; CooldownMax = 3; EsMelee = false; EsHostil = true;
    }

    public override void Configurar()
    {
      base.Configurar();
      tipo = D.I("tipoDanio", 1);
    }

    public override bool RequiereObjetivo => false;

    public override double Valor(SimBatalla b, SimUnidad objetivo)
    {
      // Útil si no puede disparar ahora pero hay enemigos que avanzan (melee lejos del frente).
      if (ExploradorSim.CantFlechas(Duenio) < 1) return 0;
      bool puedeAtacar = Duenio.Habilidades.OfType<AtaqueExplorador>().Any(h => h.Disponible(b) && h.Objetivos(b).Count > 0);
      if (puedeAtacar && Duenio.AP >= 3) return 0;
      int quePasan = b.Rivales(Duenio).Count(e => e.PosX < 3 && e.Habilidades.Any(h => h.EsMelee && h.EsHostil && !h.EsPasiva));
      return quePasan > 0 ? 2 + quePasan : 0;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      int otro = Duenio.Lado == 1 ? 2 : 1;
      // Centro: la casilla vacía de la columna 3 enemiga más cercana a su fila (por donde avanzan los melee).
      int cy = Math.Max(1, Math.Min(5, Duenio.PosY));
      int radio = Nivel == 4 ? 2 : 1;
      disparos = 2 + (Nivel == 5 ? 1 : 0);
      for (int x = 1; x <= 3; x++)
        for (int y = 1; y <= 5; y++)
        {
          if (Math.Max(Math.Abs(x - 3), Math.Abs(y - cy)) > radio || b.En(otro, x, y) != null) continue;
          b.ColocarTrampa(new SimTrampa { Nombre = "Vigilancia", Lado = otro, X = x, Y = y, Creador = Duenio, Usos = 1, Duracion = 1, Efecto = u => Disparar(b, u) });
        }

      Duenio.AP = 0;
    }

    void Disparar(SimBatalla b, SimUnidad u)
    {
      if (disparos <= 0 || !Duenio.Viva || ExploradorSim.CantFlechas(Duenio) < 1) return;
      var arco = Duenio.Habilidades.OfType<TiroconArcoSim>().FirstOrDefault();
      if (arco == null) return;
      disparos--;
      ExploradorSim.UsarFlecha(Duenio);
      int tir = b.D20(Duenio) + (Nivel > 1 ? 1 : 0) + (Nivel > 2 ? 1 : 0);
      b.L(Duenio + " dispara por Vigilancia a " + u);
      arco.DisparoReactivo(b, u, tir, tipo);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }
  }

  // ---------- Pasivas de ClaseExplorador ----------

  /// <summary>Flechas (7), Presa Completada al matar a su marca, Acechando se va al hacer daño (no en 4b), Flechas de Fuego junto a la Fogata.</summary>
  [PasivaDeClase(2, Script = "ClaseExplorador", Hash = "80abaa34543b")]
  public sealed class ClaseExploradorSim : SimHabilidad
  {
    public override bool EsPasiva => true;

    public override void AlEmpezarBatalla()
    {
      Duenio.Contadores[ExploradorSim.Flechas] = 7;
    }

    public override void AlHacerDanio(SimUnidad victima, int danio, int tipo, SimHabilidad hab)
    {
      var ac = Duenio.Habilidades.OfType<AcecharSim>().FirstOrDefault();
      if (ac != null && ac.Nivel != 5) Duenio.RemoverBuff("Acechando");
    }

    public override void AlMorirUnidad(SimUnidad muerta, SimUnidad causante)
    {
      if (causante != Duenio) return;
      int n = ExploradorSim.NivelMarca(Duenio, muerta);
      if (n <= 0) return;
      Batalla.SumarValentia(Duenio, n == 5 ? 2 : 1);
      Duenio.RemoverBuff("Presa Completada");
      Duenio.AplicarBuff(new SimBuff { Nombre = "Presa Completada", Duracion = 3 }.Con(Stat.APMax, n == 5 ? 2 : 1).Con(Stat.TSMental, n == 5 ? 3 : 2));
    }

    public override void AlIniciarTurnoDuenio()
    {
      var fog = Batalla.Trampas.FirstOrDefault(t => t.Nombre == "Fogata" && t.Lado == Duenio.Lado && Math.Abs(t.X - Duenio.PosX) <= 1 && Math.Abs(t.Y - Duenio.PosY) <= 1);
      Duenio.RemoverBuff("Flechas de Fuego");
      if (fog != null)
      {
        int nivel = Duenio.Habilidades.OfType<FogataSim>().FirstOrDefault()?.Nivel ?? 1;
        Duenio.AplicarBuff(new SimBuff { Nombre = "Flechas de Fuego", Duracion = 1 }.Con(Stat.BonusFuego, 6 + (nivel == 4 ? 3 : 0)));
      }
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Vista Lejana: en la columna de atrás al empezar el turno, +Ataque y +% daño (1 turno).</summary>
  [PasivaDeClase(2, Script = "ClaseExplorador", Hash = "80abaa34543b")]
  public sealed class VistaLejanaSim : SimHabilidad
  {
    public override bool EsPasiva => true;
    int N => (int)Duenio.Datos.S("PASIVA_VistaLejana");

    public override void AlIniciarTurnoDuenio()
    {
      if (N <= 0) return;
      if (Duenio.PosX != 1) { Duenio.RemoverBuff("Vista Lejana"); return; }
      if (Duenio.TieneBuff("Vista Lejana")) return;
      var b = new SimBuff { Nombre = "Vista Lejana", Duracion = 1 }.Con(Stat.Ataque, N >= 3 ? 2 : 1).Con(Stat.DanioPct, N == 1 ? 10 : 15);
      if (N == 4) b.Con(Stat.CritDado, 1);
      if (N == 5) b.Con(Stat.Defensa, 1);
      Duenio.AplicarBuff(b);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Acrobático: Evasión al empezar la batalla (1/1/2/3/3) y +1 TS Reflejos desde nv2.</summary>
  [PasivaDeClase(2, Script = "ClaseExplorador", Hash = "80abaa34543b")]
  public sealed class AcrobaticoSim : SimHabilidad
  {
    public override bool EsPasiva => true;

    public override void AlEmpezarBatalla()
    {
      int n = (int)Duenio.Datos.S("PASIVA_Acrobatico");
      if (n <= 0) return;
      Duenio.Evasion += n == 1 || n == 2 ? 1 : n == 3 ? 2 : 3;
      if (n > 1) Duenio.Sumar(Stat.TSReflejos, 1);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }

  /// <summary>Reconocimiento: aliados +1 PA máx (+1 iniciativa nv2, +1 nv3, +1 PA 4a) 1 turno; refuerzos enemigos 1 ronda más tarde (2 en 4b).</summary>
  [PasivaDeClase(2, Script = "ClaseExplorador", Hash = "80abaa34543b")]
  public sealed class ReconocimientoSim : SimHabilidad
  {
    public override bool EsPasiva => true;

    public override void AlEmpezarBatalla()
    {
      int n = (int)Duenio.Datos.S("PASIVA_Reconocimiento");
      if (n <= 0) return;
      foreach (SimUnidad a in Batalla.Aliados(Duenio).ToList())
      {
        var b = new SimBuff { Nombre = "Reconocimiento", Duracion = 1 }.Con(Stat.APMax, 1 + (n == 4 ? 1 : 0));
        if (n > 1) b.Con(Stat.Iniciativa, n > 2 ? 2 : 1);
        a.AplicarBuff(b);
      }

      Batalla.RondaRefuerzosExtra += n == 5 ? 2 : 1;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
