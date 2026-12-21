// Simulador de balance - El Aliento Negro
// Habilidades enemigas especiales (buffs, curas, estados, trampas, ataques con efectos extra).
// No modeladas a propósito (se ven como "sin modelo" en la cobertura): invocaciones y el ritual del Tótem
// Véase la cobertura actual para las omisiones que persisten (p. ej., ritual del Tótem).
// Varios buffs del juego dan "+% daño crítico" (mod_CriticoDañoBonus): ese stat no se usa en ningún cálculo de daño del juego, así que acá tampoco.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  /// <summary>Ayudas comunes de los modelos enemigos.</summary>
  public static class EnemigoSim
  {
    public static double PFallaTS(SimUnidad t, int tipo, double cd)
    {
      return Math.Max(0.05, Math.Min(0.95, (cd - 1 - t.AtributoTS(tipo)) / 20.0));
    }

    /// <summary>Casillas libres del lado dado, al azar.</summary>
    public static List<(int, int)> Libres(SimBatalla b, int lado, Func<int, int, bool> filtro = null)
    {
      var r = new List<(int, int)>();
      for (int x = 1; x <= 3; x++)
        for (int y = 1; y <= 5; y++)
          if (b.CeldaLibre(lado, x, y) && !b.Trampas.Any(t => t.Lado == lado && t.X == x && t.Y == y) && (filtro == null || filtro(x, y))) r.Add((x, y));
      return r.OrderBy(_ => b.Rng.Rango(0, 1000)).ToList();
    }

    public static int Otro(SimUnidad u) { return u.Lado == 1 ? 2 : 1; }
  }

  /// <summary>Base de los buffs propios de la IA (objetivo = la unidad misma, si no tiene ya el buff).</summary>
  public abstract class BuffPropioIA : SimHabilidad
  {
    protected string NombreBuff = "";

    protected BuffPropioIA() { EsHostil = false; EsMelee = false; }

    protected virtual bool Puede(SimBatalla b) { return !Duenio.TieneBuff(NombreBuff); }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return Puede(b) ? new List<SimUnidad> { Duenio } : new List<SimUnidad>();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (t.TieneBuff(NombreBuff)) return;
      t.AplicarBuff(CrearBuff());
    }

    protected abstract SimBuff CrearBuff();
  }

  // ---------------------------------------------------------------- Buffs propios

  /// <summary>Escamas de Escarcha (Draco de Hielo): con vida &lt;= 75%, +4 Armadura +2 Defensa 3 turnos.</summary>
  [ModeloDe("IAEscamasEscarcha", Hash = "a83c68e069e5")]
  public sealed class SimIAEscamasEscarcha : BuffPropioIA
  {
    public SimIAEscamasEscarcha() { CostoAP = 1; CooldownMax = 5; Prioridad = 28; NombreBuff = "Escamas de Escarcha"; }
    public override int CooldownInicialMaximo() { return 0; }
    protected override bool Puede(SimBatalla b) { return base.Puede(b) && Duenio.HP <= Duenio.HPMax * 0.75; }
    protected override SimBuff CrearBuff() { return new SimBuff { Nombre = NombreBuff, Duracion = 3 }.Con(Stat.Armadura, 4).Con(Stat.Defensa, 2); }
  }

  /// <summary>Envenenar Arma (Ladrón): Arma Envenenada 2 turnos (la Espada Corta envenena con ese buff).</summary>
  [ModeloDe("LadronEnvenenarArma", Hash = "bae6898777a4")]
  public sealed class SimLadronEnvenenarArma : BuffPropioIA
  {
    public SimLadronEnvenenarArma() { CostoAP = 3; CooldownMax = 3; Prioridad = 4; NombreBuff = "Arma Envenenada"; }
    protected override SimBuff CrearBuff() { return new SimBuff { Nombre = NombreBuff, Duracion = 2 }; }
  }

  /// <summary>Vuelo Alto: +2 Ataque +2 Defensa 2 turnos.</summary>
  [ModeloDe("IALevantarVuelo", Hash = "4e6b761a6524")]
  public sealed class SimIALevantarVuelo : BuffPropioIA
  {
    public SimIALevantarVuelo() { CostoAP = 4; CooldownMax = 3; Prioridad = 15; NombreBuff = "Vuelo Alto"; }
    protected override SimBuff CrearBuff() { return new SimBuff { Nombre = NombreBuff, Duracion = 2 }.Con(Stat.Ataque, 2).Con(Stat.Defensa, 2); }
  }

  /// <summary>Levantar Martillo (Gulek-Gul): Martillo Listo permanente, +2 Ataque +15% daño (lo consume el Martillo Pesado).</summary>
  [ModeloDe("IALevantarMartillo", Hash = "d8285d7d62d4")]
  public sealed class SimIALevantarMartillo : BuffPropioIA
  {
    public SimIALevantarMartillo() { CostoAP = 2; CooldownMax = 1; Prioridad = 15; NombreBuff = "Martillo Listo"; }
    public override int CooldownInicialMaximo() { return 0; }
    protected override SimBuff CrearBuff() { return new SimBuff { Nombre = NombreBuff }.Con(Stat.Ataque, 2).Con(Stat.DanioPct, 15); }
  }

  // ---------------------------------------------------------------- Apoyo a aliados

  /// <summary>Caricia del Bosque: cura 5 + 1d14 al aliado herido con más vida faltante (alcance 6, ±3 filas).</summary>
  [ModeloDe("CariciadelBosque", Hash = "62ed38190974")]
  public sealed class SimCariciadelBosque : SimHabilidad
  {
    public SimCariciadelBosque() { CostoAP = 2; CooldownMax = 5; EsHostil = false; EsMelee = false; Alcance = 6; Ancho = 3; }

    public override void Configurar()
    {
      base.Configurar();
      Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad));
    }

    public override int CooldownInicialMaximo() { return 0; }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(a => a.HP < a.HPMax && Math.Abs(a.PosY - Duenio.PosY) <= Ancho).ToList();
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderByDescending(a => a.HPMax - a.HP).ThenBy(a => a.PosX).ThenBy(a => Math.Abs(a.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { b.Curar(t, 5 + b.Rng.Rango(1, 15), true, Duenio); }
  }

  /// <summary>Sanar Tótem (Bruja Kale'Tav): cura 10-20 al Tótem del ritual si está herido.</summary>
  [ModeloDe("IASanarTotemBruja", Hash = "963b649a2567")]
  public sealed class SimIASanarTotemBruja : SimHabilidad
  {
    public SimIASanarTotemBruja() { CostoAP = 2; CooldownMax = 3; Prioridad = 80; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(a => a.Datos.ScriptUnidad == "TotemRitualKaleTav" && a.HP < a.HPMax).Take(1).ToList();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { b.Curar(t, b.Rng.Rango(10, 21), true, Duenio); }
  }

  /// <summary>Frenesí del Asesinato (Kale'Tav): a un aliado al azar sin el buff, +15% daño +2 Ataque -2 Defensa +1 PA máx 3 turnos.</summary>
  [ModeloDe("FerenesiDeAsesinato", Hash = "3b6de17de87a")]
  public sealed class SimFerenesiDeAsesinato : SimHabilidad
  {
    public SimFerenesiDeAsesinato() { CostoAP = 2; CooldownMax = 4; Prioridad = 15; EsHostil = false; EsMelee = false; }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(a => !a.TieneBuff("Frenesí del Asesinato")).ToList();
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos) { return pos.Count == 0 ? null : pos[b.Rng.Rango(0, pos.Count)]; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      t.AplicarBuff(new SimBuff { Nombre = "Frenesí del Asesinato", Duracion = 3 }.Con(Stat.DanioPct, 15).Con(Stat.Ataque, 2).Con(Stat.Defensa, -2).Con(Stat.APMax, 1));
    }
  }

  /// <summary>Oración de Kadryn: 4 trampas del Aliento Negro en casillas libres del propio lado (3 turnos): quien las pisa se cura 12 y gana +3 TS Fortaleza/Mental, +1 Ataque 2 turnos.</summary>
  [ModeloDe("IAOracionKadryn", Hash = "d6236acdcdf8")]
  [ModeloDe("TrampaAlientoNegro", Hash = "28f42d6968ff")]
  public sealed class SimIAOracionKadryn : SimHabilidad
  {
    public SimIAOracionKadryn() { CostoAP = 3; CooldownMax = 5; Prioridad = 12; EsHostil = false; EsMelee = false; }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return EnemigoSim.Libres(b, Duenio.Lado).Count >= 4 ? new List<SimUnidad> { Duenio } : new List<SimUnidad>();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var libres = EnemigoSim.Libres(b, Duenio.Lado);
      if (libres.Count < 4) { CooldownActual = 3; return; }
      foreach (var c in libres.Take(4))
        b.ColocarTrampa(new SimTrampa
        {
          Nombre = "Aliento Negro", Lado = Duenio.Lado, X = c.Item1, Y = c.Item2, Creador = Duenio, Usos = 1, Duracion = 3, SoloRivales = false,
          Efecto = u =>
          {
            b.Curar(u, 12, true, Duenio);
            u.RemoverBuff("Extasiado por Aliento Negro");
            u.AplicarBuff(new SimBuff { Nombre = "Extasiado por Aliento Negro", Duracion = 2 }.Con(Stat.TSFortaleza, 3).Con(Stat.TSMental, 3).Con(Stat.Ataque, 1));
          }
        });
    }
  }

  // ---------------------------------------------------------------- Estados sin tirada de ataque

  /// <summary>Chirrido de Vagranilo: alcance 4. TS Mental 11 -> Aturdido 1 y 2d4 verdadero.</summary>
  [ModeloDe("IAChirridoVagranilo", Hash = "1e6b67e5e837")]
  public sealed class SimIAChirridoVagranilo : SimHabilidad
  {
    public SimIAChirridoVagranilo() { CostoAP = 1; CooldownMax = 3; Prioridad = 5; Alcance = 4; Ancho = 1; EsMelee = false; }

    public override List<SimUnidad> Objetivos(SimBatalla b) =>
      base.Objetivos(b).Where(u => u.Inmovil <= 0).ToList();

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 3, 11)) return;
      b.AplicarEstado(t, EstadoSim.Aturdido, 1, Duenio);
      b.RecibirDanio(t, b.TirarDanio(Duenio, 2, 4), 10, false, Duenio, this);
    }
  }

  /// <summary>Juramento de Silencio (Kadryn): alcance 4, al primer enemigo no silenciado. TS Mental 13 -> Silenciado 2.</summary>
  [ModeloDe("JuramentoSilencioKadryn", Hash = "0eea3f419ca3")]
  public sealed class SimJuramentoSilencioKadryn : SimHabilidad
  {
    public SimJuramentoSilencioKadryn() { CostoAP = 3; CooldownMax = 4; Prioridad = 11; Alcance = 4; Ancho = 1; EsMelee = false; }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return base.Objetivos(b).Where(t => t.Silenciado <= 0).ToList(); }
    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos) { return pos.FirstOrDefault(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (b.TiradaSalvacion(t, 3, D.I("Dificultad", 13))) t.Silenciado = Math.Max(t.Silenciado, D.I("Duracion", 2));
    }
  }

  /// <summary>Enredar: alcance 4, mágica. TS Reflejos 12 (si no está inmóvil) -> -1 PA máx -2 Defensa 2 turnos, Inmóvil 3, Ardiendo 4.</summary>
  [ModeloDe("Enredar", Hash = "f838055dfa5b")]
  public sealed class SimEnredar : SimHabilidad
  {
    public SimEnredar() { CostoAP = 2; CooldownMax = 2; Alcance = 4; Ancho = 1; EsMelee = false; OrigenMagico = true; }

    public override void Configurar()
    {
      base.Configurar();
      Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad));
    }

    public override int CooldownInicialMaximo() { return 0; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 2, 12) || t.Inmovil <= -1 || t.Inmovil >= 1) return;
      t.AplicarBuff(new SimBuff { Nombre = "Enredadera Ardiente", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.APMax, -1).Con(Stat.Defensa, -2));
      b.AplicarEstado(t, EstadoSim.Inmovil, 3, Duenio);
      b.AplicarEstado(t, EstadoSim.Ardiendo, 4, Duenio);
    }
  }

  /// <summary>Víctima de la Masacre (Zarkil): alcance 6 (±2 filas), al más adelantado. -6 a todas las resistencias, -2 Defensa, 2 turnos.</summary>
  [ModeloDe("IAVictimaMasacre", Hash = "b474eb1eb143")]
  public sealed class SimIAVictimaMasacre : SimHabilidad
  {
    public SimIAVictimaMasacre() { CostoAP = 2; CooldownMax = 3; Prioridad = 5; Alcance = 6; Ancho = 2; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderByDescending(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (t.TieneBuff("Victima de la masacre")) return;
      var d = new SimBuff { Nombre = "Victima de la masacre", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Defensa, -2);
      foreach (Stat s in new[] { Stat.ResFuego, Stat.ResHielo, Stat.ResRayo, Stat.ResAcido, Stat.ResArcano, Stat.ResNecro, Stat.ResDivino }) d.Con(s, -6);
      t.AplicarBuff(d);
    }
  }

  /// <summary>Ataque de Cuervo (Bruja Kale'Tav): cualquier enemigo. TS Reflejos 13 -> 2-6 cortante y Ciego (-3 Ataque, -2 Defensa, -1 TS Reflejos) 2 turnos.</summary>
  [ModeloDe("IAAtaqueCuervo", Hash = "b190c3051aa1")]
  public sealed class SimIAAtaqueCuervo : SimHabilidad
  {
    public SimIAAtaqueCuervo() { CostoAP = 1; CooldownMax = 2; Prioridad = 5; Alcance = 10; Ancho = 10; EsMelee = false; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 2, 13)) return;
      b.RecibirDanio(t, b.Rng.Rango(2, 7), 1, false, Duenio, this);
      if (t.Viva && !t.TieneBuff("Ciego"))
        t.AplicarBuff(new SimBuff { Nombre = "Ciego", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Ataque, -3).Con(Stat.Defensa, -2).Con(Stat.TSReflejos, -1));
    }
  }

  // ---------------------------------------------------------------- Trampas en el lado de los héroes

  /// <summary>Improvisar Trampas (Lancero Kale'Tav): 2 trampas en casillas libres del lado de los héroes (3 turnos): 3-11 perforante; TS Reflejos 12 -> Marcado -3 Defensa 3 turnos.</summary>
  [ModeloDe("IAImprovisarTrampas", Hash = "018a3731532e")]
  [ModeloDe("TrampaImprovisadaTribal", Hash = "c1cd06ae7510")]
  public sealed class SimIAImprovisarTrampas : SimHabilidad
  {
    public SimIAImprovisarTrampas() { CostoAP = 1; CooldownMax = 4; Prioridad = 7; Alcance = 5; Ancho = 5; EsMelee = false; }

    public override bool RequiereObjetivo => false;

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      var libres = EnemigoSim.Libres(b, EnemigoSim.Otro(Duenio));
      if (libres.Count < 2) return;
      foreach (var c in libres.Take(2))
        b.ColocarTrampa(new SimTrampa
        {
          Nombre = "Trampa Improvisada", Lado = EnemigoSim.Otro(Duenio), X = c.Item1, Y = c.Item2, Creador = Duenio, Usos = 1, Duracion = 3,
          Efecto = u =>
          {
            b.RecibirDanio(u, b.Rng.Rango(1, 10) + 2, 2, false, null, null);
            if (u.Viva && b.TiradaSalvacion(u, 2, 12)) u.AplicarBuff(new SimBuff { Nombre = "Marcado", EsDebuff = true, Duracion = 3 }.Con(Stat.Defensa, -3));
          }
        });
    }
  }

  /// <summary>Mirada de Masacre (Zarkil Guerrero): desde el frente, trampas en las 3 casillas del frente enemigo (fila ±1), 1 turno. Quien entra: TS Mental 13 -> pierde todo el PA y el Zarkil gana +20% daño +2 Ataque 2 turnos.</summary>
  [ModeloDe("IAMiradadeMasacre", Hash = "d45b1ea0d821")]
  [ModeloDe("TrampaMiradamasacre", Hash = "0b2f784d5723")]
  public sealed class SimIAMiradadeMasacre : SimHabilidad
  {
    public SimIAMiradadeMasacre() { CostoAP = 1; CooldownMax = 2; Prioridad = 10; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return Duenio.PosX == 3 ? new List<SimUnidad> { Duenio } : new List<SimUnidad>(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int otro = EnemigoSim.Otro(Duenio);
      SimUnidad creador = Duenio;
      foreach (int dy in new[] { 0, -1, 1 })
      {
        int y = Duenio.PosY + dy;
        if (y < 1 || y > 5 || b.TrampaEn(otro, 3, y, "Mirada de Masacre") != null) continue;
        // se activa 0,5 s después de ponerla: no afecta a quien ya está parado ahí
        b.Trampas.Add(new SimTrampa
        {
          Nombre = "Mirada de Masacre", Lado = otro, X = 3, Y = y, Creador = creador, Usos = 1, Duracion = 1,
          Efecto = u =>
          {
            if (!creador.Viva || !b.TiradaSalvacion(u, 3, 13)) return;
            u.AP = 0;
            if (!creador.TieneBuff("Por la masacre"))
              creador.AplicarBuff(new SimBuff { Nombre = "Por la masacre", Duracion = 2 }.Con(Stat.DanioPct, 20).Con(Stat.Ataque, 2));
          }
        });
      }
    }
  }

  /// <summary>Masa Contaminada (trampa de la Alimaña): 1-8 ácido crítico sin armadura (y 1-11 necro si está Corrupto); a los Corruptos los potencia (+4 necro, regeneración 2, cura 5).</summary>
  public static class MasaContaminadaSim
  {
    public static void Poner(SimBatalla b, SimUnidad creador, int lado, int x, int y)
    {
      b.ColocarTrampa(new SimTrampa
      {
        Nombre = "Masa Contaminada", Lado = lado, X = x, Y = y, Creador = creador, Usos = 1, Duracion = 2, SoloRivales = false,
        Efecto = u =>
        {
          if (!u.Datos.Tags.Any(tag => string.Equals(tag, "Corrupto", StringComparison.OrdinalIgnoreCase)))
          {
            b.RecibirDanio(u, b.Rng.Rango(1, 9), 7, true, null, null, ignoraArmadura: true, sinBonusElemental: true);
            if (u.Viva && u.Datos.S("estado_Corrupto") != 0)
              b.RecibirDanio(u, b.Rng.Rango(1, 12), 9, false, null, null, ignoraArmadura: true, sinBonusElemental: true);
          }
          else
          {
            
            u.AplicarBuff(new SimBuff { Nombre = "Potenciado por Masa Contaminada", Duracion = 2, Stackeable = true }.Con(Stat.BonusNecro, 4));
            u.RegeneraVida = 2;
            b.Curar(u, 5, false, creador);
          }
        }
      });
    }
  }

  // ---------------------------------------------------------------- Ataques con efectos extra

  /// <summary>Ácido de Alimaña: Agilidad, 2d6 ácido (+2 roce, +4 golpe, +8 crítico), alcance 6. Si golpea, hasta 3 Masas Contaminadas alrededor del objetivo.</summary>
  [ModeloDe("IAAlimaniaAcido", Hash = "ef7bc0daaf23")]
  [ModeloDe("TrampaMasaContaminada", Hash = "bd1c7de0b575")]
  public sealed class SimIAAlimaniaAcido : AtaqueIA
  {
    public SimIAAlimaniaAcido()
    {
      Atributo = Atr.Agilidad; Dados = 2; Caras = 6; TipoDanio = 7; FlatRoce = 2; FlatGolpe = 4; FlatCrit = 8;
      CostoAP = 4; Alcance = 6; Ancho = 2; EsMelee = false; Preferencia = Pref.Base; DebuffSiempre = false;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2) return;
      var cerca = EnemigoSim.Libres(b, t.Lado, (x, y) => Math.Abs(x - t.PosX) <= 1 && Math.Abs(y - t.PosY) <= 1);
      foreach (var c in cerca.Take(3)) MasaContaminadaSim.Poner(b, Duenio, t.Lado, c.Item1, c.Item2);
    }
  }

  /// <summary>Corte de Hoz (Efigie): Fuerza, 1d10 cortante (+1 roce, +2 golpe y Sangrado 2, +4 crítico y Sangrado 3).</summary>
  [ModeloDe("IACorteHozEfigie", Hash = "03994aafceca")]
  public sealed class SimIACorteHozEfigie : AtaqueIA
  {
    public SimIACorteHozEfigie()
    {
      Atributo = Atr.Fuerza; Dados = 1; Caras = 10; TipoDanio = 1; FlatRoce = 1; FlatGolpe = 2; FlatCrit = 4;
      CostoAP = 3; Alcance = 1; Ancho = 1; EsMelee = true; DebuffSiempre = false;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r == 2) b.AplicarEstado(t, EstadoSim.Sangrado, 2, Duenio);
      if (r == 3) b.AplicarEstado(t, EstadoSim.Sangrado, 3, Duenio);
    }
  }

  /// <summary>Arquero Vengador: Agilidad +1, 2d4 perforante (+1/+3/+3), alcance 6. Si golpea: TS Fortaleza 13 -> Veneno 2.</summary>
  [ModeloDe("IAArqueroVengador", Hash = "ae18788dfdcb")]
  public sealed class SimIAArqueroVengador : AtaqueIA
  {
    public SimIAArqueroVengador()
    {
      Atributo = Atr.Agilidad; Bonus = 1; Dados = 2; Caras = 4; TipoDanio = 2; FlatRoce = 1; FlatGolpe = 3; FlatCrit = 3;
      CostoAP = 3; Alcance = 6; Ancho = 1; EsMelee = false; Preferencia = Pref.Base; DebuffSiempre = false;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r >= 2 && t.Viva && b.TiradaSalvacion(t, 1, 13)) b.AplicarEstado(t, EstadoSim.Veneno, 2, Duenio);
    }
  }

  /// <summary>Mordida de Perro Adiestrado: Fuerza, 2d6 cortante (+1/+2/+4). Golpe: TS Fortaleza 12 -> Inmóvil 1 y Sangrado 1; crítico: TS 14 -> Inmóvil 1 y Sangrado 2.</summary>
  [ModeloDe("IAMordidaPerroAdiestrado", Hash = "408c21e9da14")]
  public sealed class SimIAMordidaPerroAdiestrado : AtaqueIA
  {
    public SimIAMordidaPerroAdiestrado()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 6; TipoDanio = 1; FlatRoce = 1; FlatGolpe = 2; FlatCrit = 4;
      CostoAP = 2; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true; DebuffSiempre = false;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.Viva || !b.TiradaSalvacion(t, 1, r == 3 ? 14 : 12)) return;
      b.AplicarEstado(t, EstadoSim.Inmovil, 1, Duenio);
      b.AplicarEstado(t, EstadoSim.Sangrado, r == 3 ? 2 : 1, Duenio);
    }
  }

  // ---------------------------------------------------------------- Lote 2: ataques con estados

  /// <summary>Ayuda: fuerza a moverse al frente de su lado (Unidad.ForzarMoverAPrimeraFila: primera casilla libre desde x=3 en su fila).</summary>
  public static class MovimientoForzadoSim
  {
    public static void APrimeraFila(SimBatalla b, SimUnidad u)
    {
      if (!u.Viva || u.PosX >= 3) return;
      for (int x = 3; x > u.PosX; x--)
        if (b.En(u.Lado, x, u.PosY) == null) { b.MoverConEfectos(u, x, u.PosY); return; }
    }

    /// <summary>Unidad.EmpujarUnidad: hacia atrás hasta n casillas; si alguna en el camino está ocupada, no se mueve.</summary>
    public static void Empujar(SimBatalla b, SimUnidad u, int n)
    {
      if (!u.Viva) return;
      int destino = 0;
      for (int p = 1; p <= n; p++)
      {
        int x = u.PosX - p;
        if (x < 1) break;
        if (b.En(u.Lado, x, u.PosY) != null) { destino = 0; break; }
        destino = x;
      }
      if (destino > 0) b.MoverConEfectos(u, destino, u.PosY);
    }
  }

  /// <summary>Mordisco Ardiente: Fuerza +2, crítico +1, 2d6. Golpe o crítico: Ardiendo 2.</summary>
  [ModeloDe("IAMordiscoArdiente", Hash = "6e9bce875a04")]
  public sealed class SimIAMordiscoArdiente : AtaqueIA
  {
    public SimIAMordiscoArdiente()
    {
      Atributo = Atr.Fuerza; Bonus = 2; CritExtraHabilidad = 1; Dados = 2; Caras = 6; TipoDanio = 1;
      CostoAP = 3; Prioridad = 2; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r >= 2 && t.Viva) b.AplicarEstado(t, EstadoSim.Ardiendo, 2, Duenio);
    }
  }

  /// <summary>Chirrido Mayor (Vagranilo Mayor): zona grande alrededor del objetivo (iAlrededor 10). TS Mental 12 -> -1 PA máx -2 TS Mental 1 turno y -1 Valentía.</summary>
  [ModeloDe("IAChirridoMayor", Hash = "8a362c984d6c")]
  public sealed class SimIAChirridoMayor : SimHabilidad
  {
    public SimIAChirridoMayor() { CostoAP = 2; CooldownMax = 4; Prioridad = 4; Alcance = 8; Ancho = 5; EsMelee = false; }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o)
    {
      return b.Vivas(o.Lado).Where(u =>
        Math.Abs(u.PosX - o.PosX) + Math.Abs(u.PosY - o.PosY) <= 10).ToList();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 3, 12)) return;
      b.SumarValentia(t, -1);
      t.AplicarBuff(new SimBuff { Nombre = "Aturdido por Chirrido", EsDebuff = true, Stackeable = true, Duracion = 1, Origen = Duenio }.Con(Stat.APMax, -1).Con(Stat.TSMental, -2));
    }
  }

  /// <summary>Saboreado (Lengüetazo): -1 Defensa -2 TS Mental 3 turnos. Garra de Zarkilever sobre un Saboreado: 15 perforante extra, se cura 14 y lo quita.</summary>
  public static class SaboreadoSim
  {
    public const string Nombre = "Saboreado";

    public static void Aplicar(SimUnidad t, SimUnidad origen)
    {
      t.RemoverBuff(Nombre);
      t.AplicarBuff(new SimBuff { Nombre = Nombre, EsDebuff = true, Duracion = 3, Origen = origen }.Con(Stat.Defensa, -1).Con(Stat.TSMental, -2));
    }
  }

  [ModeloDe("IALenguetazo", Hash = "f837821ee827")]
  public sealed class SimIALenguetazo : AtaqueIA
  {
    public SimIALenguetazo()
    {
      Atributo = Atr.Fuerza; Bonus = 3; Dados = 0; Caras = 0; PlanoPrevio = 5; TipoDanio = 3;
      CostoAP = 1; CooldownMax = 3; Prioridad = 15; Alcance = 3; Ancho = 1; EsMelee = false;
    }

    public override void Configurar()
    {
      base.Configurar();
      PlanoPrevio = D.N("danioBase", PlanoPrevio);
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (t.Viva) SaboreadoSim.Aplicar(t, Duenio);
    }
  }

  [ModeloDe("IAGarraZarkilever", Hash = "db1657b01995")]
  public sealed class SimIAGarraZarkilever : AtaqueIA
  {
    public SimIAGarraZarkilever()
    {
      Atributo = Atr.Fuerza; Dados = 3; Caras = 8; TipoDanio = 2;
      CostoAP = 2; CooldownMax = 1; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.TieneBuff(SaboreadoSim.Nombre)) return;
      b.RecibirDanio(t, 15, 2, false, Duenio, this);
      b.Curar(Duenio, 14, false, Duenio);
      t.RemoverBuff(SaboreadoSim.Nombre);
    }
  }

  /// <summary>Garra Espectral: Fuerza, 1d8. TS Fortaleza 5/7/8 (roce/golpe/crítico) -> Sangrado 2.</summary>
  [ModeloDe("IAGarraEspectral", Hash = "e37dc33e7ade")]
  public sealed class SimIAGarraEspectral : AtaqueIA
  {
    public SimIAGarraEspectral()
    {
      Atributo = Atr.Fuerza; Dados = 1; Caras = 8; TipoDanio = 2;
      CostoAP = 2; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (t.Viva && b.TiradaSalvacion(t, 1, r == 1 ? 5 : r == 2 ? 7 : 8)) b.AplicarEstado(t, EstadoSim.Sangrado, 2, Duenio);
    }
  }

  /// <summary>Garra de Oso Espectral: Fuerza, 2d8, pifia con 1-2. Con cualquier resultado menos pifia: Abrumado (-1 Defensa -1 Ataque, 1 turno, acumulable).</summary>
  [ModeloDe("IAGarraOsoEspectral", Hash = "0b8bb742b945")]
  public sealed class SimIAGarraOsoEspectral : AtaqueIA
  {
    public SimIAGarraOsoEspectral()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 8; TipoDanio = 1;
      CostoAP = 2; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = b.TiradaAtaque(this, Duenio, t, tirada, ValorAtributo(), Bonus, Duenio.Get(Stat.CritDado), 1);
      if (r >= 0) Abrumar(t);
      if (r <= 0)
      {
        b.FalloAtaque(t, Duenio, true);
        if (r < 0) Duenio.AP = 0;
        t.AplicarDebuffPorAtaquesReiterados(1);
        return;
      }
      double d = TirarBase(b);
      if (r == 1) d *= 0.5;
      b.RecibirDanio(t, d, TipoDanio, r == 3, Duenio, this);
      t.AplicarDebuffPorAtaquesReiterados(1);
    }

    void Abrumar(SimUnidad t)
    {
      if (t.Viva) t.AplicarBuff(new SimBuff { Nombre = "Abrumado", EsDebuff = true, Stackeable = true, Duracion = 1, Origen = Duenio }.Con(Stat.Defensa, -1).Con(Stat.Ataque, -1));
    }
  }

  /// <summary>Ataque de Vaina: Agilidad +6, 2d11 cortante, alcance 5. Golpe o crítico: TS Fortaleza 14 -> lo arrastra al frente.</summary>
  [ModeloDe("AtaqueVaina", Hash = "b60832e2307f")]
  public sealed class SimAtaqueVaina : AtaqueIA
  {
    public SimAtaqueVaina()
    {
      Atributo = Atr.Agilidad; Bonus = 6; Dados = 2; Caras = 11; TipoDanio = 1;
      CostoAP = 2; Alcance = 5; Ancho = 3; EsMelee = false; Preferencia = Pref.Base;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r >= 2 && t.Viva && b.TiradaSalvacion(t, 1, 14)) MovimientoForzadoSim.APrimeraFila(b, t);
    }
  }

  /// <summary>Golpe de Enredadera: Fuerza, 2d8 contundente. Golpe (TS Fort 8) o crítico (TS 9), si no está inmóvil: Enredado -1 PA máx -2 Defensa 2 turnos e Inmóvil 3.</summary>
  [ModeloDe("GolpeEnredadera", Hash = "bd98b665fb0d")]
  public sealed class SimGolpeEnredadera : AtaqueIA
  {
    public SimGolpeEnredadera()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 8; TipoDanio = 3;
      CostoAP = 1; Prioridad = 5; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.Viva || !b.TiradaSalvacion(t, 1, r == 3 ? 9 : 8) || t.Inmovil <= -1 || t.Inmovil >= 1) return;
      t.AplicarBuff(new SimBuff { Nombre = "Enredado", EsDebuff = true, Stackeable = true, Duracion = 2, Origen = Duenio }.Con(Stat.APMax, -1).Con(Stat.Defensa, -2));
      b.AplicarEstado(t, EstadoSim.Inmovil, 3, Duenio);
    }
  }

  /// <summary>Mordida de Vagranilo: Fuerza, 1d10 perforante. TS Fortaleza 5/7/8 -> Sangrado 1 y Sangre Contaminada permanente (-1 Ataque -5% daño -1 TS Fortaleza, acumulable).</summary>
  [ModeloDe("IAMordidaVagranilo", Hash = "aba2b2712cd9")]
  public sealed class SimIAMordidaVagranilo : AtaqueIA
  {
    public override int CooldownInicialMaximo() => 0;
    public SimIAMordidaVagranilo()
    {
      Atributo = Atr.Fuerza; Dados = 1; Caras = 10; TipoDanio = 2;
      CostoAP = 2; CooldownMax = 1; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (!t.Viva || !b.TiradaSalvacion(t, 1, r == 1 ? 5 : r == 2 ? 7 : 8)) return;
      b.AplicarEstado(t, EstadoSim.Sangrado, 1, Duenio);
      t.AplicarBuff(new SimBuff { Nombre = "Sangre Contaminada", EsDebuff = true, Stackeable = true, Duracion = -1, Origen = Duenio }.Con(Stat.Ataque, -1).Con(Stat.DanioPct, -5).Con(Stat.TSFortaleza, -1));
    }
  }

  /// <summary>Espada Corta del Ladrón: Fuerza, 1d6 perforante. Con Arma Envenenada: golpe TS Fort 12 -> Veneno 2, crítico TS 14 -> Veneno 3, y gasta el buff.</summary>
  [ModeloDe("EspadaCortaLadron", Hash = "c9c7db45079b")]
  public sealed class SimEspadaCortaLadron : AtaqueIA
  {
    public SimEspadaCortaLadron()
    {
      Atributo = Atr.Fuerza; Dados = 1; Caras = 6; TipoDanio = 2;
      CostoAP = 2; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !Duenio.TieneBuff("Arma Envenenada")) return;
      if (t.Viva && b.TiradaSalvacion(t, 1, r == 3 ? 14 : 12)) b.AplicarEstado(t, EstadoSim.Veneno, r == 3 ? 3 : 2, Duenio);
      Duenio.RemoverBuff("Arma Envenenada");
    }
  }

  // ---------------------------------------------------------------- Lote 3: gritos, zonas y trampas de fila

  public static class ZonaSim
  {
    /// <summary>Casilla.ObtenerCasillasAlrededor(>=3) incluyendo el centro: las 8 de alrededor + ortogonales a distancia 2.</summary>
    public static List<SimUnidad> AlrededorGrande(SimBatalla b, SimUnidad o)
    {
      return b.Vivas(o.Lado).Where(u =>
      {
        int dx = Math.Abs(u.PosX - o.PosX), dy = Math.Abs(u.PosY - o.PosY);
        return Math.Max(dx, dy) <= 1 || (dx + dy == 2 && (dx == 0 || dy == 0));
      }).ToList();
    }

    /// <summary>Orden Recibida: +2 PA máx 1 turno a los otros Zarkil.</summary>
    public static void OrdenZarkil(SimBatalla b, SimUnidad u)
    {
      foreach (SimUnidad a in b.Aliados(u).Where(a => a != u && a.TieneTag("Zarkil")).ToList())
        a.AplicarBuff(new SimBuff { Nombre = "Orden Recibida", Stackeable = true, Duracion = 1 }.Con(Stat.APMax, 2));
    }
  }

  /// <summary>Grito Zarkil (Vociferador): todos los rivales TS Mental 9 -> Aturdido 1; los otros Zarkil +2 PA máx 1 turno.</summary>
  [ModeloDe("IAZarkilGrito", Hash = "3da0c002c7e5")]
  public sealed class SimIAZarkilGrito : SimHabilidad
  {
    public SimIAZarkilGrito() { CostoAP = 5; CooldownMax = 5; Prioridad = 10; Alcance = 8; Ancho = 5; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }
    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o) { return b.Vivas(o.Lado).ToList(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (b.TiradaSalvacion(t, 3, 9)) b.AplicarEstado(t, EstadoSim.Aturdido, 1, Duenio);
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      base.Resolver(b, objetivo, tirada);
      ZonaSim.OrdenZarkil(b, Duenio);
    }
  }

  /// <summary>Llamada del Comandante Zarkil: rivales TS Mental 10 -> Aturdido 1, Zarkil +2 PA máx. Convoca dos Zarkil a partir de los tres prefabs configurados.</summary>
  [ModeloDe("IALlamaDaZarkil", Hash = "3f56ee03a50d")]
  public sealed class SimIALlamaDaZarkil : SimHabilidad
  {
    public SimIALlamaDaZarkil() { CostoAP = 5; CooldownMax = 4; Prioridad = 20; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }
    public override List<SimUnidad> Objetivos(SimBatalla b) { return new List<SimUnidad> { Duenio }; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      var candidatos = new[] { "Zarkil Guerrero", "Zarkil Acechador", "Zarkil Alado" }.Where(id => b.BuscarInvocacion(id) != null).ToArray();
      if (candidatos.Length == 0) return;
      for (int i = 0; i < 2; i++) b.ConvocarRefuerzo(candidatos[b.Rng.Rango(0, candidatos.Length)], Duenio.Lado);
      b.AdelantarEntradaRefuerzos();
      foreach (SimUnidad r in b.Rivales(Duenio).ToList())
        if (b.TiradaSalvacion(r, 3, 10)) b.AplicarEstado(r, EstadoSim.Aturdido, 1, Duenio);
      ZonaSim.OrdenZarkil(b, Duenio);
    }
  }

  /// <summary>Garra Caníbal Kale'Tav: Fuerza, 2d6 cortante (+1/+2/+4). Si el objetivo queda en 60% de vida o menos: Tentado por Sangre (+2 dado crítico, -2 Defensa, 2 turnos). Su +15% daño crítico no hace nada en el juego.</summary>
  [ModeloDe("GarraCanibalKaleTav", Hash = "753b16773b05")]
  public sealed class SimGarraCanibalKaleTav : AtaqueIA
  {
    public SimGarraCanibalKaleTav()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 6; TipoDanio = 1; FlatRoce = 1; FlatGolpe = 2; FlatCrit = 4;
      CostoAP = 2; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (t.HP > t.HPMax * 0.6 || Duenio.TieneBuff("Tentado por Sangre")) return;
      Duenio.AplicarBuff(new SimBuff { Nombre = "Tentado por Sangre", Duracion = 2 }.Con(Stat.CritDado, 2).Con(Stat.Defensa, -2));
    }
  }

  /// <summary>Mordisco de Faagdan: Fuerza, 3d10 perforante (+5 golpe/crítico). Golpe TS Reflejos 9 / crítico 11 -> Armadura masticada -3 permanente (hasta 3).</summary>
  [ModeloDe("IAMordiscoFaagdan", Hash = "73902c4a7733")]
  public sealed class SimIAMordiscoFaagdan : AtaqueIA
  {
    public SimIAMordiscoFaagdan()
    {
      Atributo = Atr.Fuerza; Dados = 3; Caras = 10; TipoDanio = 2; FlatGolpe = 5; FlatCrit = 5;
      CostoAP = 4; CooldownMax = 2; Prioridad = 10; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.Viva) return;
      if (t.Buffs.Count(x => x.Nombre == "Armadura masticada") >= 3 || !b.TiradaSalvacion(t, 2, r == 3 ? 11 : 9)) return;
      t.AplicarBuff(new SimBuff { Nombre = "Armadura masticada", EsDebuff = true, Stackeable = true, Duracion = -1, Origen = Duenio }.Con(Stat.Armadura, -3));
    }
  }

  /// <summary>Crecimiento Espinoso (Árbol de los Lamentos): llena 2 filas del lado de los héroes (al azar 1-4, si ya está ocupada pasa a la siguiente) con Enredadera Espinosa persistente (5 turnos): 3-6 perforante; TS Reflejos 14 -> Enredado 1 turno e Inmóvil 1.</summary>
  [ModeloDe("CrecimientoEspinoso", Hash = "d59abf30bba7")]
  [ModeloDe("TrampaEnredaderaEspinosa", Hash = "ccaef69ef246")]
  public sealed class SimCrecimientoEspinoso : SimHabilidad
  {
    public SimCrecimientoEspinoso() { CostoAP = 3; CooldownMax = 3; Alcance = 6; Ancho = 5; EsMelee = false; }
    public override void Configurar() { base.Configurar(); Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad)); }
    public override int CooldownInicialMaximo() { return 0; }
    public override bool RequiereObjetivo => false;
    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada) { }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      int lado = EnemigoSim.Otro(Duenio);
      for (int i = 0; i < 2; i++)
      {
        int fila = b.Rng.Rango(1, 5);
        while (fila < 5 && b.TrampaEn(lado, 1, fila, "Enredadera Espinosa") != null) fila++;
        if (b.TrampaEn(lado, 1, fila, "Enredadera Espinosa") != null) continue;
        for (int x = 1; x <= 3; x++) Poner(b, lado, x, fila);
      }
    }

    void Poner(SimBatalla b, int lado, int x, int y)
    {
      b.ColocarTrampa(new SimTrampa
      {
        Nombre = "Enredadera Espinosa", Lado = lado, X = x, Y = y, Creador = Duenio, Usos = 10, Duracion = 5, Persistente = true,
        Efecto = u =>
        {
          b.RecibirDanio(u, b.Rng.Rango(1, 5) + 2, 2, false, null, null);
          if (!u.Viva || !b.TiradaSalvacion(u, 2, 14) || u.Inmovil <= -1 || u.Inmovil >= 1) return;
          u.AplicarBuff(new SimBuff { Nombre = "Enredado", EsDebuff = true, Stackeable = true, Duracion = 1 }.Con(Stat.APMax, -1).Con(Stat.Defensa, -2));
          b.AplicarEstado(u, EstadoSim.Inmovil, 1, null);
        }
      });
    }
  }

  /// <summary>Primer Golpe (Alabardero de Kadryn): desde el frente, empuja 1 atrás a quien esté en las 3 casillas del frente rival (fila ±1) y deja trampas 1 turno ahí; quien entra recibe un Golpe de Alabarda gratis. Termina el turno.</summary>
  [ModeloDe("IAPrimerGolpeAlabardero", Hash = "41fe4fe86aa5")]
  [ModeloDe("TrampaPrimerGolpeAlabardero", Hash = "fb663defb07d")]
  public sealed class SimIAPrimerGolpeAlabardero : SimHabilidad
  {
    public SimIAPrimerGolpeAlabardero() { CostoAP = 0; CooldownMax = 2; Prioridad = 0; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }
    public override List<SimUnidad> Objetivos(SimBatalla b) { return Duenio.PosX == 3 ? new List<SimUnidad> { Duenio } : new List<SimUnidad>(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      SimUnidad creador = Duenio;
      SimHabilidad golpe = creador.Habilidades.FirstOrDefault(h => h.Tipo == "IAGolpeAlabarda");
      int otro = EnemigoSim.Otro(creador);
      b.Trampas.RemoveAll(tr => tr.Creador == creador && tr.Nombre == "Primer Golpe");
      foreach (int dy in new[] { 0, -1, 1 })
      {
        int y = creador.PosY + dy;
        if (y < 1 || y > 5) continue;
        SimUnidad ocupante = b.En(otro, 3, y);
        if (ocupante != null && b.En(otro, 2, y) == null) b.MoverConEfectos(ocupante, 2, y);
        if (b.TrampaEn(otro, 3, y, "Primer Golpe") != null) continue;
        // se activa 0,5 s después: no afecta a quien quedó encima
        b.Trampas.Add(new SimTrampa
        {
          Nombre = "Primer Golpe", Lado = otro, X = 3, Y = y, Creador = creador, Usos = 1, Duracion = 1,
          Efecto = u => { if (creador.Viva && golpe != null && u.Viva) golpe.AplicarEfectos(b, u, b.D20(creador)); }
        });
      }
      creador.AP = 0;
    }
  }

  /// <summary>Lamento del Bosque: zona grande alrededor del objetivo, mágica. TS Mental 15 -> Atemorizado 3 turnos (-2 Ataque -2 TS Mental -15% daño) y -3 Valentía.</summary>
  [ModeloDe("Lamentodelbosque", Hash = "42f66cfdd8dc")]
  public sealed class SimLamentodelbosque : SimHabilidad
  {
    public SimLamentodelbosque() { CostoAP = 2; CooldownMax = 4; Alcance = 8; Ancho = 5; EsMelee = false; OrigenMagico = true; }
    public override void Configurar() { base.Configurar(); Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad)); }
    public override int CooldownInicialMaximo() { return 0; }
    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o) { return ZonaSim.AlrededorGrande(b, o); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 3, 15)) return;
      b.SumarValentia(t, -3);
      t.AplicarBuff(new SimBuff { Nombre = "Atemorizado", EsDebuff = true, Stackeable = true, Duracion = 3, Origen = Duenio }.Con(Stat.Ataque, -2).Con(Stat.TSMental, -2).Con(Stat.DanioPct, -15));
    }
  }

  /// <summary>Devorar Sangre: Fuerza, 2d10 cortante (+2/+4/+8). Golpe o crítico: TS Fortaleza 11 -> Sangre Devorada (-2 PA máx -2 Ataque, 2 turnos); contra Corruptos se pone Eufórico (+2 dado crítico -1 Defensa 3 turnos; su +20% daño crítico no hace nada en el juego).</summary>
  [ModeloDe("IADevorarSangre", Hash = "40d7c75aea56")]
  public sealed class SimIADevorarSangre : AtaqueIA
  {
    public SimIADevorarSangre()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 10; TipoDanio = 1; FlatRoce = 2; FlatGolpe = 4; FlatCrit = 8;
      CostoAP = 3; CooldownMax = 2; Prioridad = 4; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.Viva || !b.TiradaSalvacion(t, 1, 11)) return;
      t.AplicarBuff(new SimBuff { Nombre = "Sangre Devorada", EsDebuff = true, Stackeable = true, Duracion = 2, Origen = Duenio }.Con(Stat.APMax, -2).Con(Stat.Ataque, -2));
      if (t.TieneTag("Corrupto"))
        Duenio.AplicarBuff(new SimBuff { Nombre = "Eufórico", Stackeable = true, Duracion = 3 }.Con(Stat.CritDado, 2).Con(Stat.Defensa, -1));
    }
  }

  // ---------------------------------------------------------------- Lote 4

  /// <summary>Picotazo Rompehielo: Fuerza, 2d8 perforante. Golpe o crítico: TS Reflejos 10 -> Defensa vencida -2 (2 turnos). Si falla o pifia, baja del vuelo (Derribado: -1 PA máx -3 Defensa, pierde el turno).</summary>
  [ModeloDe("IAPicotazoRompehielo", Hash = "0198f15ec2d9")]
  public sealed class SimIAPicotazoRompehielo : AtaqueIA
  {
    public SimIAPicotazoRompehielo()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 8; TipoDanio = 2;
      CostoAP = 3; Prioridad = 0; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      base.AplicarEfectos(b, t, tirada);
      if (!fallo || !Duenio.Viva) return;
      Duenio.Volando = false;
      if (!Duenio.Volador) return;
      Duenio.AP = 0;
      Duenio.AplicarBuff(new SimBuff { Nombre = "Derribado", EsDebuff = true, Stackeable = true, Duracion = 2 }.Con(Stat.APMax, -1).Con(Stat.Defensa, -3));
    }

    bool fallo;

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      fallo = false;
      if (r >= 2 && t.Viva && b.TiradaSalvacion(t, 2, 10) && !t.TieneBuff("Defensa vencida"))
        t.AplicarBuff(new SimBuff { Nombre = "Defensa vencida", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Defensa, -2));
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      fallo = true;   // AlImpactar lo apaga si pegó
      base.Resolver(b, objetivo, tirada);
    }
  }

  /// <summary>Empujón de Rufián: Fuerza, 3d6 contundente (+1/+4/+6). Golpe TS Fortaleza 14 / crítico 15 -> lo empuja 2 atrás y Desestabilizado -1 PA máx 1 turno.</summary>
  [ModeloDe("IAEmpujonRufian", Hash = "cc895b36548e")]
  public sealed class SimIAEmpujonRufian : AtaqueIA
  {
    public SimIAEmpujonRufian()
    {
      Atributo = Atr.Fuerza; Dados = 3; Caras = 6; TipoDanio = 3; FlatRoce = 1; FlatGolpe = 4; FlatCrit = 6;
      CostoAP = 1; CooldownMax = 3; Prioridad = 3; Alcance = 1; Ancho = 1; EsMelee = true;
    }
    public override int CooldownInicialMaximo() { return 0; }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.Viva || !b.TiradaSalvacion(t, 1, r == 3 ? 15 : 14)) return;
      MovimientoForzadoSim.Empujar(b, t, 2);
      t.AplicarBuff(new SimBuff { Nombre = "Desestabilizado", EsDebuff = true, Stackeable = true, Duracion = 1, Origen = Duenio }.Con(Stat.APMax, -1));
    }
  }

  /// <summary>Mordida de Vagranilo Mayor: Fuerza, 2d8 perforante (+2/+4/+8). TS Fortaleza 8/10/11 -> Sangrado 2 y Sangre Contaminada; se cura 5 por cada Sangre Contaminada del objetivo.</summary>
  [ModeloDe("IAMordidaVagraniloMayor", Hash = "31332781711e")]
  public sealed class SimIAMordidaVagraniloMayor : AtaqueIA
  {
    public override int CooldownInicialMaximo() => 0;
    public SimIAMordidaVagraniloMayor()
    {
      Atributo = Atr.Fuerza; Dados = 2; Caras = 8; TipoDanio = 2; FlatRoce = 2; FlatGolpe = 4; FlatCrit = 8;
      CostoAP = 3; CooldownMax = 1; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (!t.Viva || !b.TiradaSalvacion(t, 1, r == 1 ? 8 : r == 2 ? 10 : 11)) return;
      b.AplicarEstado(t, EstadoSim.Sangrado, 2, Duenio);
      t.AplicarBuff(new SimBuff { Nombre = "Sangre Contaminada", EsDebuff = true, Stackeable = true, Duracion = -1, Origen = Duenio }.Con(Stat.Ataque, -1).Con(Stat.DanioPct, -5).Con(Stat.TSFortaleza, -1));
      int n = t.Buffs.Count(x => x.Nombre == "Sangre Contaminada");
      if (n > 0) b.Curar(Duenio, 5.0 * n, false, Duenio);
    }
  }

  /// <summary>Rayo Zarkil: sin tirada de ataque, al más atrasado. Daño fijo de dados tipo 10; TS Fortaleza -> Debilitado (-15% daño -2 Ataque, 2 turnos).</summary>
  public abstract class RayoZarkilBase : SimHabilidad
  {
    protected int Dados = 2, Caras = 4, CD = 12;

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double d = b.TirarDanio(Duenio, Dados, Caras) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      b.RecibirDanio(t, d, 10, false, Duenio, this);
      t.AplicarDebuffPorAtaquesReiterados(1);
      if (t.Viva && b.TiradaSalvacion(t, 1, CD))
        t.AplicarBuff(new SimBuff { Nombre = "Debilitado", EsDebuff = true, Stackeable = true, Duracion = 2, Origen = Duenio }.Con(Stat.DanioPct, -15).Con(Stat.Ataque, -2));
    }
  }

  [ModeloDe("IARayoZarkil", Hash = "38024d6686d4")]
  public sealed class SimIARayoZarkil : RayoZarkilBase
  {
    public SimIARayoZarkil() { CostoAP = 3; CooldownMax = 1; Prioridad = 0; Alcance = 4; Ancho = 2; EsMelee = false; OrigenMagico = true; Dados = 2; Caras = 4; CD = 12; }
    public override int CooldownInicialMaximo() { return 0; }
  }

  [ModeloDe("IARayoZarkilComandante", Hash = "fa3341f6c6a7")]
  public sealed class SimIARayoZarkilComandante : RayoZarkilBase
  {
    public SimIARayoZarkilComandante() { CostoAP = 4; CooldownMax = 2; Prioridad = 10; Alcance = 6; Ancho = 2; EsMelee = false; OrigenMagico = true; Dados = 3; Caras = 8; CD = 13; }
    public override int CooldownInicialMaximo() { return 0; }
  }

  /// <summary>Debatir Tácticas (Gulek-Gul): gratis, elige al azar (sin repetir la última) Enfoque Defensivo (+3 Armadura +3 Defensa -10% daño, 4 turnos), Agresivo (+2 dado crítico +3 Ataque -1 Defensa, 4) y, con menos de 40% de vida y sin Martillo Listo, Descanso (-4 PA máx 2 turnos, cura 75); si no, Frenético (+1 PA máx +2 dado crítico +3 Ataque -1 Defensa, 3).</summary>
  [ModeloDe("IADebatirTacticas", Hash = "16b03d3c3fae")]
  public sealed class SimIADebatirTacticas : SimHabilidad
  {
    int ultima;
    public SimIADebatirTacticas() { CostoAP = 0; CooldownMax = 3; Prioridad = 25; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }
    public override List<SimUnidad> Objetivos(SimBatalla b) { return new List<SimUnidad> { Duenio }; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad u, int tirada)
    {
      var c = new List<int>();
      if (!u.TieneBuff("Enfoque Defensivo")) c.Add(1);
      if (!u.TieneBuff("Enfoque Agresivo")) c.Add(2);
      if (u.HP < u.HPMax * 0.4 && !u.TieneBuff("Martillo Listo")) c.Add(3); else c.Add(4);
      if (c.Count > 1) c.Remove(ultima);
      if (c.Count == 0) c.Add(1);
      int e = c[b.Rng.Rango(0, c.Count)];
      ultima = e;
      switch (e)
      {
        case 1: u.AplicarBuff(new SimBuff { Nombre = "Enfoque Defensivo", Stackeable = true, Duracion = 4 }.Con(Stat.Armadura, 3).Con(Stat.Defensa, 3).Con(Stat.DanioPct, -10)); break;
        case 2: u.AplicarBuff(new SimBuff { Nombre = "Enfoque Agresivo", Stackeable = true, Duracion = 4 }.Con(Stat.CritDado, 2).Con(Stat.Ataque, 3).Con(Stat.Defensa, -1)); break;
        case 3:
          u.AplicarBuff(new SimBuff { Nombre = "Descansando", Stackeable = true, Duracion = 2 }.Con(Stat.APMax, -4));
          b.Curar(u, 75, false, u);
          break;
        default: u.AplicarBuff(new SimBuff { Nombre = "Enfoque Frenético", Stackeable = true, Duracion = 3 }.Con(Stat.APMax, 1).Con(Stat.CritDado, 2).Con(Stat.Ataque, 3).Con(Stat.Defensa, -1)); break;
      }
    }
  }

  /// <summary>Golpe de Fuego Fatuo: mágico, Fuerza, 1d10 fuego (+1 golpe, +2 crítico). Golpe o crítico: TS Mental 10 -> +2 Condenado (máx. 3).</summary>
  [ModeloDe("GolpeFuegoFatuo", Hash = "07e78f8e2547")]
  public sealed class SimGolpeFuegoFatuo : AtaqueIA
  {
    public SimGolpeFuegoFatuo()
    {
      Atributo = Atr.Fuerza; Dados = 1; Caras = 10; TipoDanio = 4; FlatGolpe = 1; FlatCrit = 2;
      CostoAP = 2; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true; OrigenMagico = true;
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      // en el juego la posesión va antes del daño
      if (r >= 2 && t.Viva && b.TiradaSalvacion(t, 3, 10)) t.Condenado = Math.Min(3, t.Condenado + 2);
    }
  }

  /// <summary>Descarga Maldita (Bruja): mágica, Agilidad +3, 2d6 arcano, alcance 4. Golpe TS Fort 12 / crítico 14 -> Maldición Ritual: -N Ataque y -N Defensa 2 turnos (N 1-3 según la vida que le falta).</summary>
  [ModeloDe("IADescargaMaldita", Hash = "5ec882ce51ba")]
  public sealed class SimIADescargaMaldita : AtaqueIA
  {
    public SimIADescargaMaldita()
    {
      Atributo = Atr.Agilidad; Bonus = 3; Dados = 2; Caras = 6; TipoDanio = 8;
      CostoAP = 3; CooldownMax = 2; Alcance = 4; Ancho = 1; EsMelee = false; OrigenMagico = true; Preferencia = Pref.Base;
    }

    public override void Configurar() { base.Configurar(); Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad)); }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2 || !t.Viva || t.TieneBuff("Maldición Ritual") || !b.TiradaSalvacion(t, 1, r == 3 ? 14 : 12)) return;
      double frac = Math.Max(0, Math.Min(1, t.HP / Math.Max(1, t.HPMax)));
      int n = Math.Max(1, Math.Min(3, 1 + (int)Math.Floor((1 - frac) * 3)));
      t.AplicarBuff(new SimBuff { Nombre = "Maldición Ritual", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Ataque, -n).Con(Stat.Defensa, -n));
    }
  }

  // ---------------------------------------------------------------- Lote 5

  public static class VueloSim
  {
    /// <summary>Unidad.BajarVuelo en su propio turno: pierde el PA que le queda y queda Derribado (-1 PA máx -3 Defensa, 2 turnos).</summary>
    public static void Bajar(SimUnidad u)
    {
      u.Volando = false;
      if (!u.Volador) return;
      u.AP = 0;
      u.AplicarBuff(new SimBuff { Nombre = "Derribado", EsDebuff = true, Stackeable = true, Duracion = 2 }.Con(Stat.APMax, -1).Con(Stat.Defensa, -3));
    }
  }

  /// <summary>Aullido de la Manada: a los lobos espectrales del lado (incluido él) +2 TS Mental +1 Ataque 3 turnos (su +15% daño crítico no hace nada en el juego). No se usa si ya lo tiene.</summary>
  [ModeloDe("AullidoDeLaManada", Hash = "0a7934874b26")]
  public sealed class SimAullidoDeLaManada : SimHabilidad
  {
    const string Buff = "Aullido de la Manada";
    public SimAullidoDeLaManada() { CostoAP = 2; CooldownMax = 4; Prioridad = 7; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }
    public override List<SimUnidad> Objetivos(SimBatalla b) { return Duenio.TieneBuff(Buff) ? new List<SimUnidad>() : new List<SimUnidad> { Duenio }; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      foreach (SimUnidad a in b.Vivas(Duenio.Lado).Where(a => a.Datos.TieneHabilidad("ReaccionMuerteLoboEspectral") || a == Duenio).ToList())
        a.AplicarBuff(new SimBuff { Nombre = Buff, Stackeable = true, Duracion = 3 }.Con(Stat.TSMental, 2).Con(Stat.Ataque, 1));
    }
  }

  /// <summary>Pisotón (Gulek-Gul): toda la primera fila rival. TS Reflejos CD 10 + Fuerza/2: 2d10 contundente +2 (mitad si se salva) y Tambaleante -1 PA máx 1 turno si falla.</summary>
  [ModeloDe("IAPisoton", Hash = "da0d3dcabdb1")]
  public sealed class SimIAPisoton : SimHabilidad
  {
    public SimIAPisoton() { CostoAP = 2; CooldownMax = 5; Prioridad = 12; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 2; }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return b.Rivales(Duenio).Where(u => u.PosX == 3 && u.Escondido <= 0).ToList(); }
    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o) { return Objetivos(b); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      bool falla = b.TiradaSalvacion(t, 2, 10 + Duenio.Get(Stat.Fuerza) / 2.0);
      double d = b.TirarDanio(Duenio, 2, 10) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      if (!falla) d /= 2;
      b.RecibirDanio(t, d + 2, 3, false, Duenio, this);
      if (falla && t.Viva) t.AplicarBuff(new SimBuff { Nombre = "Tambaleante", EsDebuff = true, Stackeable = true, Duracion = 1, Origen = Duenio }.Con(Stat.APMax, -1));
    }
  }

  /// <summary>Llamarada de Raíz: sin tirada de ataque, al más atrasado. Mitad de (2d6+3) como fuego (la parte necrótica está comentada en el juego); TS Reflejos 10 -> Ardiendo 2.</summary>
  [ModeloDe("IALlamaradaRaiz", Hash = "03f3d8b1f404")]
  public sealed class SimIALlamaradaRaiz : SimHabilidad
  {
    public SimIALlamaradaRaiz() { CostoAP = 3; CooldownMax = 0; Prioridad = 0; Alcance = 5; Ancho = 2; EsMelee = false; }
    public override int TirarCooldownInicial(SimRng rng) => CooldownMax > 1 ? rng.Rango(0, CooldownMax) : 0;

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double total = (b.TirarDanio(Duenio, 2, 6) + 3) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      b.RecibirDanio(t, Math.Ceiling(total * 0.5), 4, false, Duenio, this);
      if (t.Viva && b.TiradaSalvacion(t, 2, 10)) b.AplicarEstado(t, EstadoSim.Ardiendo, 2, null);
      t.AplicarDebuffPorAtaquesReiterados(1);
    }
  }

  /// <summary>Condena de Raíces: hasta 2 rivales visibles (cualquier lugar), mágica. TS Mental 13 -> 1d8 necrótico y Condenado (sube a máx. 3).</summary>
  [ModeloDe("IACondenaRaices", Hash = "40ed09fc0df9")]
  public sealed class SimIACondenaRaices : SimHabilidad
  {
    public SimIACondenaRaices() { CostoAP = 4; CooldownMax = 0; Prioridad = 8; Alcance = 8; Ancho = 5; EsMelee = false; OrigenMagico = true; }

    public override List<SimUnidad> Objetivos(SimBatalla b) { return b.Rivales(Duenio).Where(u => u.Escondido <= 0).ToList(); }
    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o) { return Objetivos(b).OrderBy(_ => b.Rng.Rango(0, 1000)).Take(2).ToList(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double d = b.TirarDanio(Duenio, 1, 8) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      if (!b.TiradaSalvacion(t, 3, 13)) return;
      b.RecibirDanio(t, d, 9, false, Duenio, this);
      if (t.Viva) t.Condenado = Math.Min(3, t.Condenado + Math.Max(t.Condenado, 2));
    }
  }

  /// <summary>Picado Gélido (Draco de Hielo): solo volando; a la retaguardia con menos vida. Agilidad +2, 3d10 cortante (+2, +4 crítico); crítico: Congelado 1. Después baja del vuelo.</summary>
  [ModeloDe("IAPicadoGelido", Hash = "f889574584db")]
  public sealed class SimIAPicadoGelido : SimHabilidad
  {
    public SimIAPicadoGelido() { CostoAP = 3; CooldownMax = 4; Prioridad = 20; Alcance = 4; Ancho = 5; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 1; }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return Duenio.Volando ? b.Rivales(Duenio).Where(u => u.Escondido <= 0).ToList() : new List<SimUnidad>();
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      var atras = pos.Where(u => u.PosX <= 2).ToList();
      return (atras.Count > 0 ? atras : pos).OrderBy(u => u.HP).FirstOrDefault();
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      base.Resolver(b, objetivo, tirada);
      if (Duenio.Viva) VueloSim.Bajar(Duenio);
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      int r = b.TiradaAtaque(this, Duenio, t, tirada, Duenio.Get(Stat.Agilidad), 2, Duenio.Get(Stat.CritDado));
      if (r <= 0)
      {
        b.FalloAtaque(t, Duenio, false);
        if (r < 0) Duenio.AP = 0;
        return;
      }
      bool crit = r == 3;
      double d = b.TirarDanio(Duenio, 3, 10) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      if (r == 1) d /= 2;
      b.RecibirDanio(t, d + (crit ? 4 : 2), 1, crit, Duenio, this);
      if (crit && t.Viva) b.AplicarEstado(t, EstadoSim.Congelado, 1, Duenio);
      t.AplicarDebuffPorAtaquesReiterados(1);
    }
  }

  /// <summary>Martillo Pesado (Gulek-Gul): solo con Martillo Listo (y Levantar Martillo ya recargado); gasta todo el PA (1-4). Fuerza +3, 4d10 contundente +4; golpe o crítico: la mitad de 4d10 a cada unidad alrededor del objetivo. Consume el Martillo Listo.</summary>
  [ModeloDe("IAMartilloPesado", Hash = "8e528d07d815")]
  public sealed class SimIAMartilloPesado : AtaqueIA
  {
    public SimIAMartilloPesado()
    {
      Atributo = Atr.Fuerza; Bonus = 3; Dados = 4; Caras = 10; TipoDanio = 3; FlatRoce = 4; FlatGolpe = 4; FlatCrit = 4;
      CostoAP = 4; CooldownMax = 1; Alcance = 1; Ancho = 2; EsMelee = true;
    }
    public override int CooldownInicialMaximo() { return 1; }

    bool Listo()
    {
      if (!Duenio.TieneBuff("Martillo Listo")) return false;
      SimHabilidad lev = Duenio.Habilidades.FirstOrDefault(h => h.Tipo == "IALevantarMartillo");
      return lev == null || lev.CooldownActual <= 0;
    }

    public override bool Disponible(SimBatalla b)
    {
      if (!Listo()) return false;
      CostoAP = Math.Max(1, Math.Min(4, (int)Math.Ceiling(Duenio.AP)));
      return base.Disponible(b);
    }

    protected override void AlImpactar(SimBatalla b, SimUnidad t, int r)
    {
      if (r < 2) return;
      foreach (SimUnidad u in b.Vivas(t.Lado).Where(u => u != t && Math.Max(Math.Abs(u.PosX - t.PosX), Math.Abs(u.PosY - t.PosY)) <= 1).ToList())
        b.RecibirDanio(u, b.TirarDanio(Duenio, Dados, Caras) / 2.0, TipoDanio, false, Duenio, this);
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      base.Resolver(b, objetivo, tirada);
      Duenio.RemoverBuff("Martillo Listo");
    }
  }

  /// <summary>Perdición (Espectro): mágica, alcance 3, al más adelantado no inmóvil. TS Mental 13 -> -1 PA máx -2 Ataque -2 TS Mental -10 res. necrótica, 3 turnos.</summary>
  [ModeloDe("Perdicion", Hash = "0d887853bf00")]
  public sealed class SimPerdicion : SimHabilidad
  {
    public SimPerdicion() { CostoAP = 2; CooldownMax = 4; Alcance = 3; Ancho = 1; EsMelee = false; OrigenMagico = true; }
    public override void Configurar() { base.Configurar(); Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad)); }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.Where(u => u.Inmovil <= 0).OrderBy(u => u.PosX).ThenBy(u => Math.Abs(u.PosY - Duenio.PosY)).LastOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      if (!b.TiradaSalvacion(t, 3, 13)) return;
      t.AplicarBuff(new SimBuff { Nombre = "Perdición", EsDebuff = true, Stackeable = true, Duracion = 3, Origen = Duenio }.Con(Stat.APMax, -1).Con(Stat.Ataque, -2).Con(Stat.TSMental, -2).Con(Stat.ResNecro, -10));
    }
  }

  // ---------------------------------------------------------------- Lote 6

  /// <summary>Condena Feroz (Bruja Kale'Tav): a un aliado (no ella) sin el buff, preferiblemente adelante: Condenado 3 y +15% daño +2 Ataque +5 TS Mental 3 turnos.</summary>
  [ModeloDe("IACondenaFerozBruja", Hash = "7bb2b2fa0510")]
  public sealed class SimIACondenaFerozBruja : SimHabilidad
  {
    const string Buff = "Condena Feroz";
    public SimIACondenaFerozBruja() { CostoAP = 3; CooldownMax = 3; Prioridad = 11; EsHostil = false; EsMelee = false; }
    public override int TirarCooldownInicial(SimRng rng) => CooldownMax > 0 ? rng.Rango(0, CooldownMax + 1) : 0;

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      return b.Aliados(Duenio).Where(a => a != Duenio && (!a.TieneBuff(Buff) || a.Condenado < 3)).ToList();
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderBy(a => a.TieneBuff(Buff) ? 1 : 0).ThenBy(a => a.Condenado >= 3 ? 1 : 0).ThenByDescending(a => a.PosX)
        .ThenBy(a => Math.Abs(a.PosY - Duenio.PosY)).ThenByDescending(a => a.Get(Stat.Ataque) + a.Get(Stat.Poder)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      t.Condenado = Math.Max(t.Condenado, 3);
      t.RemoverBuff(Buff);
      t.AplicarBuff(new SimBuff { Nombre = Buff, Duracion = 3 }.Con(Stat.DanioPct, 15).Con(Stat.Ataque, 2).Con(Stat.TSMental, 5));
    }
  }

  /// <summary>Liturgia de Putrefacción (Kadryn): mágica, al más atrasado. 1d2 necrótico; TS Mental 15 -> Putrefacción -2 Defensa -2 Armadura -3 res. necrótica, 2 turnos.</summary>
  [ModeloDe("IALiturgiaPutrefaccion", Hash = "c0f852b5e81b")]
  public sealed class SimIALiturgiaPutrefaccion : SimHabilidad
  {
    public SimIALiturgiaPutrefaccion() { CostoAP = 3; CooldownMax = 3; Prioridad = 5; Alcance = 4; Ancho = 2; EsMelee = false; OrigenMagico = true; }
    public override int CooldownInicialMaximo() { return 0; }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      b.RecibirDanio(t, b.TirarDanio(Duenio, 1, 2) / 100.0 * (100 + Duenio.Get(Stat.DanioPct)), 9, false, Duenio, this);
      if (!t.Viva || !b.TiradaSalvacion(t, 3, 15) || t.TieneBuff("Putrefacción")) return;
      t.AplicarBuff(new SimBuff { Nombre = "Putrefacción", EsDebuff = true, Duracion = 2, Origen = Duenio }.Con(Stat.Defensa, -2).Con(Stat.Armadura, -2).Con(Stat.ResNecro, -3));
    }
  }

  /// <summary>Enterrar (Raíz de Fuego): se entierra 2 de sus turnos (invulnerable, pierde el siguiente), emerge en una casilla libre de su lado, se cura 10-25 y queda Emergida 1 turno (+15% daño y +15 Ataque, tal cual el juego). Simplificación: enterrada sigue en su casilla (los héroes pueden gastar ataques en ella).</summary>
  [ModeloDe("IAEnterrarRaizFuego", Hash = "0a939df43746")]
  public sealed class SimIAEnterrarRaizFuego : SimHabilidad
  {
    public SimIAEnterrarRaizFuego() { CostoAP = 4; CooldownMax = 7; Prioridad = 15; EsHostil = false; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 3; }
    public override List<SimUnidad> Objetivos(SimBatalla b) { return Duenio.TieneBuff("Enterrado") ? new List<SimUnidad>() : new List<SimUnidad> { Duenio }; }

    public override void AplicarEfectos(SimBatalla b, SimUnidad u, int tirada)
    {
      u.Invulnerable = Math.Max(u.Invulnerable, 2);
      u.Aturdido = Math.Max(u.Aturdido, 1);
      int restantes = 2;
      u.AplicarBuff(new SimBuff
      {
        Nombre = "Enterrado", Duracion = -1,
        AlIniciarTurno = x =>
        {
          if (--restantes > 0) return;
          x.RemoverBuff("Enterrado");
          var libres = EnemigoSim.Libres(b, x.Lado);
          if (libres.Count > 0) b.Mover(x, libres[0].Item1, libres[0].Item2);
          b.Curar(x, b.Rng.Rango(10, 26), false, x);
          x.AplicarBuff(new SimBuff { Nombre = "Emergida", Stackeable = true, Duracion = 1 }.Con(Stat.DanioPct, 15).Con(Stat.Ataque, 15));
        }
      });
    }
  }

  /// <summary>Golpe de Espectro del Bosque: Fuerza +2, 3d6+4 necrótico (+4 golpe, +8 crítico). Al usarlo pierde lo etéreo: -100 Armadura 2 turnos.</summary>
  [ModeloDe("GolpeEspectroBosque", Hash = "950d4fee98f2")]
  public sealed class SimGolpeEspectroBosque : AtaqueIA
  {
    public SimGolpeEspectroBosque()
    {
      Atributo = Atr.Fuerza; Bonus = 2; Dados = 3; Caras = 6; PlanoPrevio = 4; TipoDanio = 9; FlatGolpe = 4; FlatCrit = 8;
      CostoAP = 3; Prioridad = 1; Alcance = 1; Ancho = 1; EsMelee = true;
    }

    protected override void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      Duenio.RemoverBuff("En plano material");
      Duenio.AplicarBuff(new SimBuff { Nombre = "En plano material", Duracion = 2 }.Con(Stat.Armadura, -100));
      base.Resolver(b, objetivo, tirada);
    }
  }

  // ---------------------------------------------------------------- Lote 7

  /// <summary>Aliento Helado (Draco de Hielo): desde el frente, las 3 columnas rivales en su fila ±1. 3d8 hielo; TS Reflejos 13: si falla, daño completo y Congelado 1, si no, la mitad.</summary>
  [ModeloDe("IAAlientoHelado", Hash = "f5d040f15168")]
  public sealed class SimIAAlientoHelado : SimHabilidad
  {
    int cd = 13;
    public SimIAAlientoHelado() { CostoAP = 3; CooldownMax = 3; Prioridad = 30; EsMelee = false; }
    public override int CooldownInicialMaximo() { return 0; }

    public override void Configurar()
    {
      base.Configurar();
      Prioridad = D.I("pPrioridad", D.I("prioridad", Prioridad));
      cd = D.I("dificultadReflejos", cd);
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      if (Duenio.PosX != 3) return new List<SimUnidad>();
      return b.Rivales(Duenio).Where(u => Math.Abs(u.PosY - Duenio.PosY) <= 1 && u.Escondido <= 0).ToList();
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o) { return Objetivos(b).OrderByDescending(u => u.PosX).ToList(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double d = b.TirarDanio(Duenio, 3, 8) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      bool falla = b.TiradaSalvacion(t, 2, cd);
      if (!falla) d *= 0.5;
      b.RecibirDanio(t, d, 5, false, Duenio, this);
      if (falla && t.Viva) b.AplicarEstado(t, EstadoSim.Congelado, 1, Duenio);
    }
  }

  /// <summary>Embestida de Faagdan: toda la fila del objetivo (el más adelantado, alcance 5). 3d8 contundente; TS Reflejos 12 -> lo corre a una fila libre de al lado y Derribado (-2 PA máx -2 Defensa, 1 turno, no acumula).</summary>
  [ModeloDe("IAEmbestidaFaagdan", Hash = "f06d5ed16cb8")]
  public sealed class SimIAEmbestidaFaagdan : SimHabilidad
  {
    int dados = 3, caras = 8, tipo = 3, cd = 12;
    public SimIAEmbestidaFaagdan() { CostoAP = 3; CooldownMax = 3; Prioridad = 15; Alcance = 5; Ancho = 0; EsMelee = false; }

    public override void Configurar()
    {
      base.Configurar();
      dados = D.I("XdDanio", dados); caras = D.I("daniodX", caras); tipo = D.I("tipoDanio", tipo); cd = D.I("fortitudeDC", cd);
    }

    public override SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      return pos.OrderByDescending(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).FirstOrDefault();
    }

    public override List<SimUnidad> Afectados(SimBatalla b, SimUnidad o) { return b.Vivas(o.Lado).Where(u => u.PosY == o.PosY).OrderByDescending(u => u.PosX).ToList(); }

    public override void AplicarEfectos(SimBatalla b, SimUnidad t, int tirada)
    {
      double d = b.TirarDanio(Duenio, dados, caras) / 100.0 * (100 + Duenio.Get(Stat.DanioPct));
      b.RecibirDanio(t, d, tipo, false, Duenio, this);
      if (!t.Viva || !b.TiradaSalvacion(t, 2, cd)) return;
      var lados = new List<int>();
      foreach (int dy in new[] { 1, -1 })
        if (t.PosY + dy >= 1 && t.PosY + dy <= 5 && b.En(t.Lado, t.PosX, t.PosY + dy) == null) lados.Add(t.PosY + dy);
      if (lados.Count > 0) b.MoverConEfectos(t, t.PosX, lados[b.Rng.Rango(0, lados.Count)]);
      if (t.Viva && !t.TieneBuff("Derribado"))
        t.AplicarBuff(new SimBuff { Nombre = "Derribado", EsDebuff = true, Duracion = 1, Origen = Duenio }.Con(Stat.APMax, -2).Con(Stat.Defensa, -2));
    }
  }

  /// <summary>Pústula Corrompida: avanza hasta el frente (simplificado: 1 casilla por uso, 1 PA). En el turno siguiente a llegar explota (3 PA) sobre la primera columna rival con enemigos en su fila ±1 (esa columna y la de atrás): 4d10+5 ácido, TS Reflejos 13 mitad, TS Fortaleza 11 -> Enfermo (-3 TS Fort -15% daño -1 PA máx, permanente); a sus aliados adyacentes la mitad; deja Masas Contaminadas y muere. Si la matan, explota sobre el atacante cuerpo a cuerpo y sus aliados adyacentes. Falta: las masas que deja al avanzar.</summary>
  [ModeloDe("IAPustulaCorrompida", Hash = "5b752f71d33d")]
  public sealed class SimIAPustulaCorrompida : SimHabilidad
  {
    bool habilitada, explotando;
    public SimIAPustulaCorrompida() { CostoAP = 3; CooldownMax = 0; Prioridad = 10; EsHostil = false; EsMelee = false; }

    public override void AlIniciarTurnoDuenio()
    {
      if (Duenio.PosX == 3) habilitada = true;
    }

    public override List<SimUnidad> Objetivos(SimBatalla b)
    {
      if (Duenio.PosX < 3)
      {
        CostoAP = 1;
        return b.En(Duenio.Lado, Duenio.PosX + 1, Duenio.PosY) == null ? new List<SimUnidad> { Duenio } : new List<SimUnidad>();
      }
      CostoAP = 3;
      return habilitada && Centro(b) > 0 ? new List<SimUnidad> { Duenio } : new List<SimUnidad>();
    }

    int Centro(SimBatalla b)
    {
      int otro = EnemigoSim.Otro(Duenio);
      for (int x = 3; x >= 1; x--)
        if (b.Vivas(otro).Any(u => u.PosX == x && Math.Abs(u.PosY - Duenio.PosY) <= 1)) return x;
      return 0;
    }

    public override void AplicarEfectos(SimBatalla b, SimUnidad u, int tirada)
    {
      if (Duenio.PosX < 3) { b.MoverConEfectos(Duenio, Duenio.PosX + 1, Duenio.PosY); return; }
      int cx = Centro(b);
      if (cx == 0) { Duenio.AP = 0; return; }
      int otro = EnemigoSim.Otro(Duenio), fila = Duenio.PosY;
      explotando = true;
      var enemigos = b.Vivas(otro).Where(e => (e.PosX == cx || e.PosX == Math.Max(1, cx - 1)) && Math.Abs(e.PosY - fila) <= 1).ToList();
      var aliados = Adyacentes(b);
      foreach (SimUnidad e in enemigos) if (e.Viva) Golpear(b, e);
      foreach (SimUnidad a in aliados) if (a.Viva) DanioAliado(b, a);
      foreach (int dy in new[] { 0, -1, 1 })
      {
        int y = fila + dy;
        if (y >= 1 && y <= 5 && b.En(otro, cx, y) == null && !b.Trampas.Any(t => t.Lado == otro && t.X == cx && t.Y == y))
          MasaContaminadaSim.Poner(b, Duenio, otro, cx, y);
      }
      b.Matar(Duenio);
    }

    public override void AlMorirPropio(SimBatalla b, SimUnidad causante, SimHabilidad hab)
    {
      if (explotando) return;
      explotando = true;
      bool melee = causante != null && causante.Viva && hab != null && hab.EsMelee;
      foreach (SimUnidad a in Adyacentes(b).Where(a => !melee || a != causante)) if (a.Viva) DanioAliado(b, a);
      if (melee) Golpear(b, causante);
    }

    List<SimUnidad> Adyacentes(SimBatalla b)
    {
      return b.Vivas(Duenio.Lado).Where(a => a != Duenio && Math.Abs(a.PosX - Duenio.PosX) + Math.Abs(a.PosY - Duenio.PosY) == 1).ToList();
    }

    double Danio(SimBatalla b) { return (b.TirarDanio(Duenio, 4, 10) + 5) / 100.0 * (100 + Duenio.Get(Stat.DanioPct)); }

    void Golpear(SimBatalla b, SimUnidad t)
    {
      double d = Danio(b);
      if (!b.TiradaSalvacion(t, 2, 13)) d *= 0.5;
      b.RecibirDanio(t, d, 7, false, Duenio, this);
      if (t.Viva && b.TiradaSalvacion(t, 1, 11) && !t.TieneBuff("Enfermo"))
        t.AplicarBuff(new SimBuff { Nombre = "Enfermo", EsDebuff = true, Duracion = -1, Origen = Duenio }.Con(Stat.TSFortaleza, -3).Con(Stat.DanioPct, -15).Con(Stat.APMax, -1));
    }

    void DanioAliado(SimBatalla b, SimUnidad a) { b.RecibirDanio(a, Danio(b) * 0.5, 7, false, Duenio, this); }
  }
}
