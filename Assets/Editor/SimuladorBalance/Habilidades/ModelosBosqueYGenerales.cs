// Modelos cotejados contra los scripts de combate de Unity. Solo Editor.
namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  [ModeloDe("AtaqueRaiz", Hash = "79ef5a6166c3")]
  public sealed class SimAtaqueRaiz : AtaqueIA
  {
    public SimAtaqueRaiz()
    {
      CostoAP = 1; Prioridad = 1; Alcance = 4; Ancho = 1; Bonus = 1;
      Dados = 1; Caras = 11; TipoDanio = 2; AfectaObstaculos = true; EsIntrinseca = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (t.Viva && b.TiradaSalvacion(t, 1, r == 1 ? 7 : r == 3 ? 10 : 9))
        b.AplicarEstado(t, EstadoSim.Sangrado, 1, Duenio);
    }
  }

  [ModeloDe("IAArcoGoblin", Hash = "acb1898317e8")]
  public sealed class SimIAArcoGoblin : AtaqueIA
  {
    public SimIAArcoGoblin()
    {
      CostoAP = 1; Alcance = 5; Ancho = 1; Bonus = 10; Dados = 8; Caras = 1;
      TipoDanio = 1; Atributo = Atr.Agilidad; Preferencia = Pref.Fondo;
      EsMelee = false; AfectaObstaculos = true; EsIntrinseca = true;
    }
  }

  [ModeloDe("GolpeFeerico", Hash = "d3c6eaa993de")]
  [ModeloDe("SuerteAlMorir", Hash = "4a58a8410f76")]
  public sealed class SimGolpeFeerico : AtaqueIA
  {
    public override bool EsPasiva => Tipo == "SuerteAlMorir";
    public SimGolpeFeerico()
    {
      CostoAP = 2; Prioridad = 10; Dados = 1; Caras = 6; PlanoPrevio = 2;
      TipoDanio = 3; EsIntrinseca = true;
    }
    public override bool Disponible(SimBatalla b) => Duenio.AP >= CostoAP && base.Disponible(b);
    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos) => pos.FirstOrDefault();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = b.TiradaAtaque(this, Duenio, t, tirada, Duenio.Get(Stat.Fuerza), 0, Duenio.Get(Stat.CritDado));
      if (r <= 0)
      {
        b.FalloAtaque(t, Duenio, true);
        if (r < 0) Duenio.AP = 0;
      }
      else
      {
        double d = TirarBase(b) * (r == 1 ? 0.5 : 1);
        if (r >= 2 && b.TiradaSalvacion(t, 3, D.I("dificultadMental", 11)))
          AplicarSuerte(t, Duenio, false, 2, false);
        b.RecibirDanio(t, d, 3, r == 3, Duenio, this);
      }
      t.AplicarDebuffPorAtaquesReiterados(1);
    }
    static void AplicarSuerte(SimUnidad t, SimUnidad origen, bool buena, int turnos, bool omitirTick)
    {
      string nombre = buena ? "Buena Suerte" : "Mala Suerte";
      var actual = t.Buffs.FirstOrDefault(x => x.Nombre == nombre);
      if (actual != null)
      {
        if (actual.Duracion >= 0 && turnos + (omitirTick ? 1 : 0) > actual.Duracion + (actual.OmitirSiguienteTick ? 1 : 0))
        {
          actual.Duracion = turnos;
          actual.OmitirSiguienteTick = omitirTick;
        }
        return;
      }
      t.AplicarBuff(new SimBuff { Nombre = nombre, Duracion = turnos, EsDebuff = !buena, OmitirSiguienteTick = omitirTick, Origen = origen });
    }
    public override void AlMorirPropio(SimBatalla b, SimUnidad causante, SimHabilidad hab)
    {
      if (causante == null || causante == Duenio || !causante.Viva) return;
      // SuerteAlMorir es un componente auxiliar (no IAHabilidad) del prefab HadaCeniza.
      if (EsPasiva || (Duenio.Datos.Id == "HadaCeniza" && !Duenio.Habilidades.Any(h => h.Tipo == "SuerteAlMorir")))
        AplicarSuerte(causante, Duenio, true, D.I("turnos", 2), b.Activa == causante);
    }
  }

  [ModeloDe("BurlaFeerica", Hash = "d3a30a26d961")]
  public sealed class SimBurlaFeerica : SimHabilidad
  {
    public SimBurlaFeerica() { CostoAP = 2; CooldownMax = 3; Prioridad = 12; Alcance = 3; Ancho = 3; EsMelee = false; }
    public override int CooldownInicialMaximo() => 0;
    public override bool Disponible(SimBatalla b) => Duenio.AP >= CostoAP && base.Disponible(b);
    public override List<SimUnidad> Objetivos(SimBatalla b) => base.Objetivos(b).Where(t => !t.EsIA && t.Provocador() == null).ToList();
    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos) => pos.FirstOrDefault();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!t.EsIA && t.Provocador() == null && b.TiradaSalvacion(t, 3, D.I("dificultadMental", 11)))
        t.AplicarBuff(new SimBuff { Nombre = "Provocado", Duracion = D.I("duracion", 1), EsDebuff = true, Origen = Duenio });
    }
  }

  [ModeloDe("GolpeGarroteFanatico", Hash = "4e334f249f59")]
  public sealed class SimGolpeGarroteFanatico : AtaqueIA
  {
    public SimGolpeGarroteFanatico()
    {
      CostoAP = 2; Prioridad = 10; Atributo = Atr.Ninguno; Dados = 1; Caras = 5;
      PlanoPrevio = 3; TipoDanio = 3; AfectaObstaculos = true; EsIntrinseca = true;
    }
    public override bool Disponible(SimBatalla b) => Duenio.AP >= CostoAP && base.Disponible(b);
    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos) => pos.FirstOrDefault();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double anterior = Factor;
      if (t.Datos.S("estado_Corrupto") != 0) Factor *= 1.2;
      try { base.AplicarEfectos(b, t, tirada); }
      finally { Factor = anterior; }
    }
  }

  [ModeloDe("IAHabilidadDummy", Hash = "ca2474d7d163")]
  public sealed class SimIAHabilidadDummy : SimHabilidad
  {
    public SimIAHabilidadDummy() { CostoAP = 0; Prioridad = int.MinValue; EsHostil = EsMelee = false; }
    public override List<SimUnidad> Objetivos(SimBatalla b) => Duenio.AP > 0 ? new List<SimUnidad>{Duenio} : new List<SimUnidad>();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { Duenio.AP = 0; }
  }

  [ModeloDe("IAAlimaniaProliferar", Hash = "24da0a90f84d")]
  public sealed class SimIAAlimaniaProliferar : SimHabilidad
  {
    public SimIAAlimaniaProliferar()
    {
      CostoAP = 4; CooldownMax = 3; Prioridad = 4; Alcance = 6; Ancho = 2; EsHostil = EsMelee = false;
    }
    public override int TirarCooldownInicial(SimRng rng) => CooldownMax > 0 ? rng.Rango(0, CooldownMax + 1) : 0;
    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      // IAHabilidad no-hostil habilita el uso usando una unidad del bando como ancla.
      return new List<SimUnidad>{Duenio};
    }
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var libres = EnemigoSim.Libres(b, Duenio.Lado, (x,y) =>
      {
        int dx = Math.Abs(x - Duenio.PosX), dy = Math.Abs(y - Duenio.PosY);
        return dx + dy <= 3 && dx <= 2 && dy <= 2;
      });
      foreach (var c in libres.Take(3)) MasaContaminadaSim.Poner(b, Duenio, Duenio.Lado, c.Item1, c.Item2);
    }
  }

  [ModeloDe("IAInvocarRaizMalditaBruja", Hash = "52fa4f417bb3")]
  public sealed class SimInvocarRaizMalditaBruja : SimHabilidad
  {
    static readonly int[] dx = {3, 2, 1}, dy = {0, -1, 1};
    public SimInvocarRaizMalditaBruja()
    {
      CostoAP = 3; CooldownMax = 5; Prioridad = 12; EsMelee = EsHostil = false;
    }
    public override int TirarCooldownInicial(SimRng rng) => CooldownMax > 0 ? rng.Rango(0, CooldownMax + 1) : 0;
    (int, int) Casilla(SimBatalla b)
    {
      foreach (int d in dy)
      {
        int y = Duenio.PosY + d;
        if (y < 1 || y > 5) continue;
        foreach (int x in dx)
          if (b.CeldaLibre(Duenio.Lado, x, y) && !b.Trampas.Any(t => t.Lado == Duenio.Lado && t.X == x && t.Y == y))
            return (x, y);
      }
      return (0, 0);
    }
    public override List<SimUnidad> Objetivos(SimBatalla b) =>
      Casilla(b).Item1 > 0 && b.BuscarInvocacion("Raiz Maldita") != null ? new List<SimUnidad>{Duenio} : new List<SimUnidad>();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var (x,y) = Casilla(b);
      if (x != 0) b.Invocar("Raiz Maldita", Duenio.Lado, x, y);
      Duenio.AP = 0;
    }
  }

  [ModeloDe("IALlamadaEspectral", Hash = "f3ca299178e9")]
  public sealed class SimLlamadaEspectral : SimHabilidad
  {
    // El prefab actual del Árbol Vengativo tiene las tres variantes configuradas con Fuego Fatuo.
    public SimLlamadaEspectral() { CostoAP = 4; CooldownMax = 7; Prioridad = 20; Alcance = Ancho = 0; EsHostil = EsMelee = false; }
    public override int CooldownInicialMaximo() => 0;
    public override List<SimUnidad> Objetivos(SimBatalla b) => b.BuscarInvocacion("Fuego Fatuo") != null ? new List<SimUnidad>{Duenio} : new List<SimUnidad>();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      b.ConvocarRefuerzo("Fuego Fatuo", Duenio.Lado);
      b.ConvocarRefuerzo("Fuego Fatuo", Duenio.Lado);
      b.AdelantarEntradaRefuerzos();
    }
  }

  [ModeloDe("PilaresDeLuz", Hash = "0eb4903ab23b")]
  public sealed class SimPilaresDeLuz : SimHabilidad
  {
    public SimPilaresDeLuz() { EsHostil = EsMelee = false; CostoAP = 5; Esforzable = 2; CooldownMax = 7; }
    public override void Configurar()
    {
      CostoAP -= (Nivel > 2 ? 1 : 0) + (Nivel == 5 ? 1 : 0);
      base.Configurar();
    }
    public override List<SimUnidad> Objetivos(SimBatalla b) =>
      Celdas(b).Any() && Duenio.Provocador() == null ? new List<SimUnidad>{Duenio} : new List<SimUnidad>();
    IEnumerable<((int x, int y) p, List<int> filas, double valor)> Celdas(SimBatalla b)
    {
      var amenazas = b.Rivales(Duenio).Where(u => u.Habilidades.Any(h => h.EsMelee && h.EsHostil) && u.PosX >= 2).ToList();
      if (amenazas.Count == 0) yield break;
      for (int x = 1; x <= 3; x++)
        for (int y = 1; y <= 5; y++)
        {
          int dx = Math.Abs(x - Duenio.PosX), dy = Math.Abs(y - Duenio.PosY);
          if (dx + dy > 3 || dx > 2 || dy > 2 || !b.CeldaLibre(Duenio.Lado, x, y)) continue;
          var filas = new[] {y, y - 1, y + 1}.Where(r => b.CeldaLibre(Duenio.Lado, x, r)).Take(Nivel == 5 ? 3 : 2).ToList();
          double valor = amenazas.Count(t => filas.Any(r => Math.Abs(r - t.PosY) <= 1)) * (x == 3 ? 2 : x == 2 ? 1 : 0.5);
          if (valor > 0) yield return ((x, y), filas, valor);
        }
    }
    public override double Valor(SimBatalla b, SimUnidad t) => Celdas(b).Select(c => c.valor).DefaultIfEmpty().Max();
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var punto = Celdas(b).OrderByDescending(c => c.valor).ThenByDescending(c => c.filas.Count).FirstOrDefault();
      if (punto.filas == null) return;
      foreach (int y in punto.filas)
        b.Obstaculos.Add(new SimObstaculo
        {
          Creador = Duenio, Lado = Duenio.Lado, X = punto.p.x, Y = y, Nivel = Nivel,
          Vida = Nivel > 1 ? 20 : 14, Dureza = Nivel == 4 ? 3 : 0, Duracion = Nivel == 5 ? 4 : 3
        });
    }
  }

  [ModeloDe("ManifestacionArcana", Hash = "4c33a96d4ff5")]
  public sealed class SimManifestacionArcana : SimHabilidad
  {
    public SimManifestacionArcana() { CostoAP = 7; CostoPM = 1; Esforzable = 3; CooldownMax = 7; EsHostil = EsMelee = false; }
    public override bool Disponible(SimBatalla b) => Duenio.Provocador() == null
      && CanalizadorSim.E(Duenio) >= D.I("requiereRecurso", Nivel == 5 ? 1 : 2) && base.Disponible(b);
    IEnumerable<(int x,int y)> Celdas(SimBatalla b)
    {
      for (int x = 3; x >= 1; x--)
        for (int y = 1; y <= 5; y++)
          if (Math.Abs(x-Duenio.PosX) <= 2 && Math.Abs(y-Duenio.PosY) <= 2
           && !(Math.Abs(x-Duenio.PosX) == 2 && Math.Abs(y-Duenio.PosY) == 2)
           && b.CeldaLibre(Duenio.Lado,x,y)) yield return (x,y);
    }
    public override List<SimUnidad> Objetivos(SimBatalla b) =>
      b.BuscarInvocacion("ManifestacionArcana") != null && Celdas(b).Any() ? new List<SimUnidad>{Duenio} : new List<SimUnidad>();
    public override double Valor(SimBatalla b, SimUnidad t) => 7 + 2 * b.Trampas.Count(x => x.Nombre == CanalizadorSim.Residuo);
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var punto = Celdas(b).OrderByDescending(c => c.x).ThenBy(c => Math.Abs(c.y - Duenio.PosY)).FirstOrDefault();
      if (punto.x == 0) return;
      var nuevo = b.Invocar("ManifestacionArcana", Duenio.Lado, punto.x, punto.y);
      if (nuevo == null) return;
      int residuos = b.Trampas.RemoveAll(x => x.Nombre == CanalizadorSim.Residuo);
      nuevo.AplicarBuff(new SimBuff {Nombre = "Energía absorbida"}.Con(Stat.DanioPct, residuos * 5).Con(Stat.HPMax, residuos * 6)
        .Con(Stat.Ataque, Nivel > 1 ? 1 : 0).Con(Stat.Defensa, Nivel > 2 ? 1 : 0).Con(Stat.APMax, Nivel == 4 ? 1 : 0));
      nuevo.HP = nuevo.HPMax;
    }
  }

}
