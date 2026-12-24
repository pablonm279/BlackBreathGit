// Simulador de balance - El Aliento Negro
// Estado de una unidad durante una batalla simulada. Replica los campos de Unidad que importan para las reglas.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  public enum Stat
  {
    HPMax, Iniciativa, APMax, ValMax, Fuerza, Agilidad, Poder, Armadura,
    ResFuego, ResHielo, ResRayo, ResAcido, ResArcano, ResNecro, ResDivino,
    Defensa, Ataque, DanioPct, CritDado, CritDadoRecibido, CritDanioPct, TSReflejos, TSFortaleza, TSMental,
    ReduccionDanioPct, ReduccionCritPct, AumentoCritRecibidoPct, ResEstadosPct, ResMagicaPct,
    EspinasPlano, EspinasPct, PenetracionArmadura,
    BonusFuego, BonusHielo, BonusRayo, BonusAcido, BonusArcano, BonusNecro, BonusDivino,
    Cantidad
  }

  /// <summary>Un buff/debuff como el componente Buff del juego: deltas sobre stats y una duración en turnos del portador.</summary>
  public class SimBuff
  {
    public string Nombre = "";
    public bool EsDebuff;
    public int Duracion = -1;          // turnos del portador; -1 = permanente
    public bool Stackeable;
    public bool OmitirSiguienteTick;
    public SimUnidad Origen;
    public int Nivel;                  // dato libre (nivel de la marca, stacks...)
    public readonly List<KeyValuePair<Stat, double>> Cant = new List<KeyValuePair<Stat, double>>();
    public readonly List<KeyValuePair<Stat, double>> Perc = new List<KeyValuePair<Stat, double>>();
    public double Barrera;
    internal readonly List<KeyValuePair<Stat, double>> Aplicado = new List<KeyValuePair<Stat, double>>();
    public Action<SimUnidad> AlIniciarTurno;   // efectos custom (opcional)
    public Action<SimUnidad> AlTerminarTurno;  // reacciones al terminar el turno del portador (TipoTrigger 5)
    public Action<SimUnidad> AlRemover;

    public SimBuff Con(Stat s, double cant)
    {
      Cant.Add(new KeyValuePair<Stat, double>(s, cant));
      return this;
    }

    public SimBuff ConPct(Stat s, double pct)
    {
      Perc.Add(new KeyValuePair<Stat, double>(s, pct));
      return this;
    }
  }

  public class SimUnidad
  {
    public readonly DatosUnidad Datos;
    public readonly int Id;
    public string Nombre;
    public int Lado;                 // 1 enemigos (ladoA), 2 jugador (ladoB)
    public int PosX;                 // 1 retaguardia .. 3 frente
    public int PosY;                 // 1..5
    public bool EsHeroe;             // personaje del jugador (no IA)
    public bool EsIA => !EsHeroe;
    public bool Grande;
    public bool Viva => HP > 0 && !Retirada;
    public bool Retirada;            // huyó por moral u otra salida del campo
    public bool EsRefuerzo;
    public bool EnCampo = true;

    readonly double[] stat = new double[(int)Stat.Cantidad];
    public double HP;
    public double AtMaxHP;           // vida base (escalado por Fuerza)
    public double AP;
    public double Valentia;
    public double Barrera;
    public double IniciativaActual;
    public double ModAtaqueIA;       // IA: solo los bonos de ataque por encima del base (al exportar)
    public double AtaqueBase;        // mod_Ataque al crear: los buffs de Ataque se suman al ModAtaqueIA
    public double ModAtaqueIAActual => ModAtaqueIA + (Get(Stat.Ataque) - AtaqueBase);

    // Estados (mismos nombres que Unidad). -1 = inmune.
    public int Ardiendo, Congelado, Aturdido, Silenciado, Evasion, Inmovil, ArmaduraRota, Acido, Sangrado, Veneno,
      Invulnerable, RegeneraVida, RegeneraArmadura, APModificador, ResistenciasReducidas, Condenado, CondenadoSeguidos, Escudado;
    public int DefensaAtaquesRepetidos;
    public bool EsEtereo;
    public bool Volador;
    public bool Volando;
    public bool EsInmovilNativo;     // esInmobil
    public int Escondido;
    public double MaxHPPerdidoPorSangrado;

    public readonly List<string> Tags = new List<string>();
    public readonly List<SimHabilidad> Habilidades = new List<SimHabilidad>();
    public readonly List<SimBuff> Buffs = new List<SimBuff>();
    public int CostoMovimientoAP = 1;
    public bool PuedeVerEscondidos;
    public bool InmuneTrampas, InmuneCeguera;
    public bool AtaqueBaseSumaEnIA;

    // Estadísticas de la batalla
    public double DanioHecho, DanioRecibido, CuracionHecha;
    public int Bajas, TurnosJugados, AccionesUsadas;
    public int AccionesEnTurno;      // habilidades usadas en el turno actual (Descansado)
    public bool IniciativaTirada;
    public int RondaCaida = -1;
    public readonly Dictionary<string, int> UsosHabilidad = new Dictionary<string, int>();
    public readonly Dictionary<string, double> DanioPorHabilidad = new Dictionary<string, double>();
    public SimUnidad UltimoAtacante;
    public object Memoria;           // estado libre para habilidades especiales
    public readonly Dictionary<string, double> Contadores = new Dictionary<string, double>();   // recursos (flechas, cargas...)
    public double Contador(string k) { return Contadores.TryGetValue(k, out double v) ? v : 0; }
    public void SumarContador(string k, double d) { Contadores[k] = Contador(k) + d; }

    public SimUnidad(DatosUnidad d, int id, int lado)
    {
      Datos = d;
      Id = id;
      Lado = lado;
      Nombre = d.Nombre;
      EsHeroe = d.Tipo == "heroe";
      Grande = d.Grande;
      Tags.AddRange(d.Tags);
      if (d.S("estado_Corrupto") != 0 && !Tags.Contains("Corrupto")) Tags.Add("Corrupto");   // Unidad.estado_Corrupto

      stat[(int)Stat.HPMax] = d.S("mod_maxHP", d.S("at_maxHP", 10));
      AtMaxHP = d.S("at_maxHP", stat[(int)Stat.HPMax]);
      stat[(int)Stat.Iniciativa] = d.S("mod_iniciativa");
      stat[(int)Stat.APMax] = d.S("mod_maxAccionP", 3);
      stat[(int)Stat.ValMax] = d.S("mod_maxValentiaP", 5);
      stat[(int)Stat.Fuerza] = d.S("mod_CarFuerza");
      stat[(int)Stat.Agilidad] = d.S("mod_CarAgilidad");
      stat[(int)Stat.Poder] = d.S("mod_CarPoder");
      stat[(int)Stat.Armadura] = d.S("mod_Armadura");
      stat[(int)Stat.ResFuego] = d.S("mod_ResFuego");
      stat[(int)Stat.ResHielo] = d.S("mod_ResHielo");
      stat[(int)Stat.ResRayo] = d.S("mod_ResRayo");
      stat[(int)Stat.ResAcido] = d.S("mod_ResAcido");
      stat[(int)Stat.ResArcano] = d.S("mod_ResArcano");
      stat[(int)Stat.ResNecro] = d.S("mod_ResNecro");
      stat[(int)Stat.ResDivino] = d.S("mod_ResDivino");
      stat[(int)Stat.Defensa] = d.S("mod_Defensa", 10);
      stat[(int)Stat.Ataque] = d.S("mod_Ataque");
      stat[(int)Stat.DanioPct] = d.S("mod_DanioPorcentaje");
      stat[(int)Stat.CritDado] = d.S("mod_CriticoRangoDado");
      stat[(int)Stat.CritDadoRecibido] = d.S("bonusCritDadoRecibido");
      stat[(int)Stat.CritDanioPct] = d.S("mod_CriticoDañoBonus");
      stat[(int)Stat.TSReflejos] = d.S("mod_TSReflejos");
      stat[(int)Stat.TSFortaleza] = d.S("mod_TSFortaleza");
      stat[(int)Stat.TSMental] = d.S("mod_TSMental");
      stat[(int)Stat.ReduccionDanioPct] = d.S("reduccionDanioRecibidoPorcentaje");
      stat[(int)Stat.ReduccionCritPct] = d.S("reduccionDanioCriticoRecibidoPorcentaje");
      stat[(int)Stat.AumentoCritRecibidoPct] = d.S("aumentoDanioCriticoRecibidoPorcentaje");
      stat[(int)Stat.ResEstadosPct] = d.S("resistenciaEstadosPorcentaje");
      stat[(int)Stat.ResMagicaPct] = d.S("resistenciaMagicaPorcentaje");
      stat[(int)Stat.EspinasPlano] = d.S("espinasDanioPlano");
      stat[(int)Stat.EspinasPct] = d.S("espinasDanioPorcentaje");
      stat[(int)Stat.PenetracionArmadura] = d.S("penetracionArmaduraPlano");
      stat[(int)Stat.BonusFuego] = d.S("bonusdam_fuego");
      stat[(int)Stat.BonusHielo] = d.S("bonusdam_hielo");
      stat[(int)Stat.BonusRayo] = d.S("bonusdam_rayo");
      stat[(int)Stat.BonusAcido] = d.S("bonusdam_acido");
      stat[(int)Stat.BonusArcano] = d.S("bonusdam_arcano");
      stat[(int)Stat.BonusNecro] = d.S("bonusdam_necro");
      stat[(int)Stat.BonusDivino] = d.S("bonusdam_divino");

      ModAtaqueIA = d.S("modAtaqueIA", 0);
      AtaqueBase = stat[(int)Stat.Ataque];
      HP = d.S("HP_actual", 0) > 0 ? Math.Min(d.S("HP_actual"), stat[(int)Stat.HPMax]) : stat[(int)Stat.HPMax];
      Barrera = d.S("barreraDeDanio");
      EsEtereo = d.S("esEtereo") != 0;
      Volador = d.S("unidadVoladora") != 0;
      EsInmovilNativo = d.S("esInmobil") != 0;
      CostoMovimientoAP = (int)d.S("costoMovimientoAP", 1);
      PuedeVerEscondidos = d.S("bPuedeVerEscondidos") != 0;
      InmuneTrampas = d.S("inmunidad_Trampas") != 0;
      InmuneCeguera = d.S("inmunidad_Ceguera") != 0;

      // Inmunidades: el prefab pone el estado en -1.
      Ardiendo = Ini(d, "estado_ardiendo");
      Congelado = Ini(d, "estado_congelado");
      Aturdido = Ini(d, "estado_aturdido");
      Inmovil = Ini(d, "estado_inmovil");
      Acido = Ini(d, "estado_acido");
      Sangrado = Ini(d, "estado_sangrado");
      Veneno = Ini(d, "estado_veneno");
      Silenciado = Math.Max(0, Ini(d, "estado_silenciado"));
    }

    static int Ini(DatosUnidad d, string campo)
    {
      return d.S(campo) < 0 ? -1 : 0;
    }

    public double Get(Stat s)
    {
      return stat[(int)s];
    }

    /// <summary>Suma a un stat con los escalados del juego: Agilidad mueve Defensa, Poder las 5 resistencias elementales, Fuerza la vida.</summary>
    public void Sumar(Stat s, double delta)
    {
      if (delta == 0) return;
      stat[(int)s] += delta;
      switch (s)
      {
        case Stat.Agilidad:
          stat[(int)Stat.Defensa] += delta;
          break;
        case Stat.Poder:
          stat[(int)Stat.ResFuego] += delta;
          stat[(int)Stat.ResHielo] += delta;
          stat[(int)Stat.ResRayo] += delta;
          stat[(int)Stat.ResAcido] += delta;
          stat[(int)Stat.ResArcano] += delta;
          break;
        case Stat.Fuerza:
          double dv = AtMaxHP * 0.10 * delta;
          stat[(int)Stat.HPMax] = Math.Max(1, stat[(int)Stat.HPMax] + dv);
          HP = Math.Max(0, Math.Min(HP + dv, stat[(int)Stat.HPMax]));
          break;
        case Stat.HPMax:
          if (HP > stat[(int)Stat.HPMax]) HP = stat[(int)Stat.HPMax];
          break;
      }
    }

    public double HPMax => stat[(int)Stat.HPMax];
    public double APMax => stat[(int)Stat.APMax];

    // ---------- Buffs ----------
    /// <summary>Unidad.ObtenerProvocadorVigente: el origen vivo del buff Provocado.</summary>
    public SimUnidad Provocador()
    {
      SimBuff p = Buffs.FirstOrDefault(x => x.Nombre == "Provocado" && x.Origen != null && x.Origen.Viva);
      return p?.Origen;
    }

    public bool TieneBuff(string nombre)
    {
      foreach (SimBuff b in Buffs) if (b.Nombre == nombre) return true;
      return false;
    }

    public SimBuff BuscarBuff(string nombre)
    {
      foreach (SimBuff b in Buffs) if (b.Nombre == nombre) return b;
      return null;
    }

    public bool AplicarBuff(SimBuff b)
    {
      if (!b.Stackeable && TieneBuff(b.Nombre)) return false;
      b.Aplicado.Clear();
      foreach (var kv in b.Perc)
      {
        double antes = Get(kv.Key);
        double delta = antes * (kv.Value / 100.0);
        Sumar(kv.Key, delta);
        b.Aplicado.Add(new KeyValuePair<Stat, double>(kv.Key, delta));
      }

      foreach (var kv in b.Cant)
      {
        Sumar(kv.Key, kv.Value);
        b.Aplicado.Add(new KeyValuePair<Stat, double>(kv.Key, kv.Value));
      }

      if (b.Barrera > 0) Barrera += b.Barrera;
      Buffs.Add(b);
      return true;
    }

    public void RemoverBuff(SimBuff b)
    {
      if (!Buffs.Remove(b)) return;
      for (int i = b.Aplicado.Count - 1; i >= 0; i--) Sumar(b.Aplicado[i].Key, -b.Aplicado[i].Value);
      b.AlRemover?.Invoke(this);
    }

    public void RemoverBuff(string nombre)
    {
      SimBuff b = BuscarBuff(nombre);
      while (b != null)
      {
        RemoverBuff(b);
        b = BuscarBuff(nombre);
      }
    }

    /// <summary>Al terminar su turno (Unidad.ReducirDuracionBuffs).</summary>
    public void ReducirDuracionBuffs()
    {
      for (int i = Buffs.Count - 1; i >= 0; i--)
      {
        SimBuff b = Buffs[i];
        if (b.Duracion < 0) continue;
        if (b.OmitirSiguienteTick) { b.OmitirSiguienteTick = false; continue; }
        b.Duracion--;
        if (b.Duracion <= 0) RemoverBuff(b);
      }
    }

    // ---------- Lecturas de reglas ----------
    public bool TieneTag(string tag)
    {
      foreach (string t in Tags) if (string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)) return true;
      return false;
    }

    /// <summary>Unidad.ObtenerdefensaActual.</summary>
    public double DefensaActual()
    {
      double def = Get(Stat.Defensa) - DefensaAtaquesRepetidos + Math.Max(0, Evasion);
      if (Aturdido > 0) { def -= 5; def -= Math.Max(0, Evasion); }
      if (Congelado > 0) { def -= 2; def -= Math.Max(0, Evasion); }
      return def;
    }

    /// <summary>Unidad.ObtenerArmaduraActual.</summary>
    public double ArmaduraActual()
    {
      double r = Get(Stat.Armadura) - Math.Max(0, ArmaduraRota) - Math.Max(0, Acido) + Math.Max(0, Congelado) * 2;
      return r < 0 ? 0 : r;
    }

    /// <summary>Unidad.ObtenerResistenciaA: 1 fuego, 2 hielo, 3 rayo, 4 ácido, 5 arcano, 6 necro, 7 divino.</summary>
    public double ResistenciaA(int tipo)
    {
      double r;
      switch (tipo)
      {
        case 1: r = Get(Stat.ResFuego); break;
        case 2: r = Get(Stat.ResHielo); break;
        case 3: r = Get(Stat.ResRayo); break;
        case 4: r = Get(Stat.ResAcido); break;
        case 5: r = Get(Stat.ResArcano); break;
        case 6: r = Get(Stat.ResNecro); break;
        case 7: r = Get(Stat.ResDivino); break;
        default: r = 0; break;
      }

      return r - ResistenciasReducidas;
    }

    public double AtributoTS(int tipo)
    {
      switch (tipo)
      {
        case 1: return Get(Stat.TSFortaleza);
        case 2: return Get(Stat.TSReflejos);
        case 3: return Get(Stat.TSMental);
        default: return 0;
      }
    }

    public void AplicarDebuffPorAtaquesReiterados(int cant)
    {
      if (DefensaAtaquesRepetidos < 3) DefensaAtaquesRepetidos += cant;
    }

    public void CambiarAP(double n)
    {
      AP += n;
    }

    public override string ToString()
    {
      return Nombre + "#" + Id;
    }
  }
}
