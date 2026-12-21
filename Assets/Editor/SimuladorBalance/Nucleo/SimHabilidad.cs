// Simulador de balance - El Aliento Negro
// Base de las habilidades simuladas. Cada habilidad del juego tiene su clase acá (carpeta Habilidades),
// registrada con [ModeloDe("NombreDeLaClaseDelJuego")]. Los números salen del export (DatosHabilidad).

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;

  /// <summary>Marca qué clase del juego simula esta clase. Hash = huella del script cuando se escribió el modelo.</summary>
  [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
  public sealed class ModeloDeAttribute : Attribute
  {
    public readonly string TipoJuego;
    public string Hash { get; set; } = "";
    public ModeloDeAttribute(string tipoJuego)
    {
      TipoJuego = tipoJuego;
    }
  }

  public abstract class SimHabilidad
  {
    public SimUnidad Duenio;
    public DatosHabilidad D;
    public string Tipo = "";
    public string Nombre = "";
    public int Nivel = 1;

    // Comunes a Habilidad / IAHabilidad
    public int CostoAP = 2;
    public int CostoPM;               // costo de Valentía (héroes)
    public int CooldownMax;
    public int CooldownActual;
    public bool ConservarPrimerTick;
    public int Esforzable;            // héroes: PA que se pueden deber
    public int Prioridad;             // IA: mayor primero
    public int Alcance = 1;           // hAlcance
    public int Ancho = 1;             // hAncho (IA) / ancho de rango (héroes)
    public bool EsMelee = true;
    public bool EsHostil = true;
    public bool AfectaObstaculos;
    public bool OrigenMagico;
    public bool EsIntrinseca;         // se puede usar silenciado
    public bool PifiaValentiaAplicadaEnUso;
    public bool EsDiscreta;           // no revela al usuario escondido
    public bool DesdeSigilo;          // el usuario estaba escondido al usar (antes de revelarse)

    /// <summary>true = no se usa activamente (pasivas, reacciones): solo engancha eventos.</summary>
    public virtual bool EsPasiva => false;

    public virtual void Configurar()
    {
      // Lee los campos estándar del export. Las subclases leen los suyos.
      Nombre = D.T("nombre", Tipo);
      CostoAP = D.I("costoAP", CostoAP);
      CostoPM = D.I("costoPM", CostoPM);
      Esforzable = D.I("esforzable", Esforzable);
      OrigenMagico = D.B("origenMagico", OrigenMagico);
      EsHostil = D.B("esHostil", EsHostil);
      EsMelee = D.B("esMelee", EsMelee);
      EsDiscreta = D.B("esDiscreta", EsDiscreta);
      EsIntrinseca = D.B("EsIntrinsecaDuranteSilencio", EsIntrinseca);
      // Habilidad.EsIntrinsecaDuranteSilencio(Unidad) es método, no propiedad exportable.
      if (Tipo == "ImprovisarFlechas" || Tipo == "CorteDaga" || Tipo == "TiroBallestaDeMano") EsIntrinseca = true;
      if (D.Base == "IAHabilidad")
      {
        CooldownMax = D.I("hCooldownMax", CooldownMax);
        Prioridad = D.I("prioridad", Prioridad);
        Alcance = D.I("hAlcance", Alcance);
        Ancho = D.I("hAncho", Ancho);
        AfectaObstaculos = D.B("afectaObstaculos", AfectaObstaculos);
      }
      else
      {
        CooldownMax = D.I("cooldownMax", CooldownMax);
        AfectaObstaculos = D.B("bAfectaObstaculos", AfectaObstaculos);
      }
    }

    public virtual int CooldownInicialMaximo()
    {
      return CooldownMax;
    }

    public virtual int TirarCooldownInicial(SimRng rng)
    {
      int max = CooldownInicialMaximo();
      return max > 0 ? rng.Rango(1, max + 1) : 0;
    }

    // ---------- Disponibilidad ----------
    public virtual bool Disponible(SimBatalla b)
    {
      if (EsPasiva || CooldownActual > 0) return false;
      if (Duenio.Silenciado > 0 && !EsIntrinseca) return false;
      if (Duenio.EsIA) return CostoAP <= Duenio.AP + 1;    // IAUnidad.HayHabilidadesPosibles: 1 PA de tolerancia
      if (CostoPM > 0 && Duenio.Valentia < CostoPM) return false;
      return TieneAP(out _);
    }

    /// <summary>Habilidad.tieneAPSuficientes.</summary>
    public bool TieneAP(out int esfuerzo)
    {
      esfuerzo = 0;
      int ap = (int)Duenio.AP;
      if (ap < 1) return false;
      int idx = ap + Esforzable - CostoAP;
      if (idx < 0) return false;
      if (idx < Esforzable && Esforzable > 0) esfuerzo = Esforzable - idx;
      return true;
    }

    // ---------- Objetivos ----------
    /// <summary>Objetivos válidos (unidades vivas) desde la posición actual.</summary>
    public virtual List<SimUnidad> Objetivos(SimBatalla b)
    {
      return EsHostil ? ObjetivosHostiles(b, Alcance, Ancho) : ObjetivosAliados(b, Alcance, false);
    }

    /// <summary>
    /// IAHabilidad.ListaHayObjetivosAlAlcance (hostil) y Casilla.ObtenerCasillasRango para héroes:
    /// ancho = diferencia de fila máxima, alcance = columnas; melee gana alcance si no hay nada adelante.
    /// </summary>
    public List<SimUnidad> ObjetivosHostiles(SimBatalla b, int alcance, int ancho)
    {
      int alcanceReal = alcance + BonusAlcanceMelee(b);
      var r = new List<SimUnidad>();
      foreach (SimUnidad t in b.Rivales(Duenio))
      {
        if (t.Escondido > 0 && !(Duenio.EsIA && Duenio.PuedeVerEscondidos)) continue;
        SimBatalla.Distancia(Duenio, t.Lado, t.PosX, t.PosY, out int vert, out int hor);
        if (Math.Abs(vert) > ancho) continue;
        if (Math.Abs(hor) > alcanceReal) continue;
        r.Add(t);
      }

      // Provocado: solo puede apuntar al provocador (BattleManager.TryFiltrarObjetivosHostilesPorProvocacion).
      SimUnidad prov = Duenio.Provocador();
      if (prov != null) r.RemoveAll(t => t != prov);

      // Inmóvil: melee solo adyacente (TryFiltrarObjetivosMeleePorInmovilizacion).
      if (EsMelee && Duenio.Inmovil > 0)
      {
        r.RemoveAll(t =>
        {
          SimBatalla.Distancia(Duenio, t.Lado, t.PosX, t.PosY, out int v, out int h);
          return h > 1 || Math.Abs(v) > 1;
        });
      }

      return r;
    }

    /// <summary>Alcance extra melee: desde el frente, +1/+2 si las columnas enemigas de adelante están vacías.</summary>
    public int BonusAlcanceMelee(SimBatalla b)
    {
      if (!EsMelee) return 0;
      int extra = 0;
      if (Duenio.PosX == 3) extra += ColumnasVaciasEnemigas(b);
      if (Duenio.PosX == 2 && b.En(Duenio.Lado, 3, Duenio.PosY) != null)
      {
        // IA: +columnas+1; héroes: +1
        extra += Duenio.EsIA ? ColumnasVaciasEnemigas(b) + 1 : 1;
      }

      return extra;
    }

    int ColumnasVaciasEnemigas(SimBatalla b)
    {
      int otro = Duenio.Lado == 1 ? 2 : 1;
      int y = Duenio.PosY;
      for (int dy = -1; dy <= 1; dy++)
      {
        if (b.En(otro, 3, y + dy) != null) return 0;
      }

      for (int dy = -1; dy <= 1; dy++)
      {
        if (b.En(otro, 2, y + dy) != null) return 1;
      }

      return 2;
    }

    /// <summary>Aliados a distancia (filas + columnas) &lt;= alcance. incluirse: si cuenta al dueño.</summary>
    public List<SimUnidad> ObjetivosAliados(SimBatalla b, int alcance, bool incluirse)
    {
      var r = new List<SimUnidad>();
      foreach (SimUnidad t in b.Aliados(Duenio))
      {
        if (t == Duenio && !incluirse) continue;
        int dist = Math.Abs(t.PosY - Duenio.PosY) + Math.Abs(t.PosX - Duenio.PosX);
        if (dist <= alcance) r.Add(t);
      }

      return r;
    }

    /// <summary>IAHabilidad.EstablecerObjetivoPrioritario por defecto: el más adelantado, luego la fila más cercana.</summary>
    public virtual SimUnidad ObjetivoPrioritarioIA(SimBatalla b, List<SimUnidad> pos)
    {
      if (pos.Count == 0) return null;
      if (!EsHostil) return pos.OrderBy(x => x.HP / Math.Max(1, x.HPMax)).First();
      if (!EsMelee && pos.Count > 1)
      {
        // ReordenarObjetivosHostilesDeRango: 30% el más adelantado; si no, el más atrasado (fila más cercana).
        if (b.Rng.Pct(30)) return pos.OrderByDescending(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).First();
        return pos.OrderBy(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).First();
      }

      return pos.OrderByDescending(x => x.PosX).ThenBy(x => Math.Abs(x.PosY - Duenio.PosY)).First();
    }

    /// <summary>Unidades afectadas si se apunta a ese objetivo (áreas y zonas sobreescriben).</summary>
    public virtual List<SimUnidad> Afectados(SimBatalla b, SimUnidad objetivo)
    {
      return new List<SimUnidad> { objetivo };
    }

    // ---------- Uso ----------
    /// <summary>Paga costos y resuelve sobre el objetivo elegido. Devuelve false si no se pudo usar.</summary>
    public virtual bool Usar(SimBatalla b, SimUnidad objetivo)
    {
      if (objetivo == null && RequiereObjetivo) return false;
      int esfuerzo = 0;
      if (!Duenio.EsIA && !TieneAP(out esfuerzo)) return false;
      Duenio.AP -= CostoAP;
      if (!Duenio.EsIA && Duenio.AP < 0) Duenio.AP = 0;
      if (CostoPM > 0) Duenio.Valentia -= CostoPM;
      CooldownActual = CooldownMax;
      if (esfuerzo > 0) AplicarEsfuerzo(esfuerzo);
      Duenio.AccionesEnTurno++;
      Duenio.AccionesUsadas++;
      Duenio.UsosHabilidad.TryGetValue(Tipo, out int n);
      Duenio.UsosHabilidad[Tipo] = n + 1;
      b.L(Duenio + " usa " + Tipo + (objetivo != null ? " sobre " + objetivo : ""));

      PifiaValentiaAplicadaEnUso = false;
      DesdeSigilo = Duenio.Escondido > 0;
      if (EsHostil && !EsDiscreta && Duenio.Escondido > 0) Duenio.Escondido = 0;   // Habilidad: se revela al usar algo hostil
      int tirada = b.D20(Duenio);   // Habilidad.ResolverInterno: una tirada base para todos los objetivos
      SimBuff interc = null;
      if (EsHostil && EsMelee && objetivo != null && objetivo.Lado != Duenio.Lado && Afectados(b, objetivo).Count == 1)
      {
        // ReaccionRiposte.TryPrepararIntercepcion: un duelista adyacente con Riposte toma el golpe (+Defensa).
        foreach (SimUnidad a in b.Aliados(objetivo).ToList())
        {
          var r = a.Habilidades.FirstOrDefault(h => h.PuedeInterceptar(b, objetivo, Duenio));
          if (r == null) continue;
          b.Intercambiar(a, objetivo);
          interc = new SimBuff { Nombre = "Interceptando", Duracion = 1 }.Con(Stat.Defensa, r.BonoDefensaIntercepcion());
          a.AplicarBuff(interc);
          r.AlInterceptar();
          b.L(a + " intercepta el ataque a " + objetivo);
          objetivo = a;
          break;
        }
      }

      Resolver(b, objetivo, tirada);
      if (interc != null) objetivo.RemoverBuff(interc);
      PifiaValentiaAplicadaEnUso = false;
      return true;
    }

    public virtual bool RequiereObjetivo => true;

    /// <summary>Aplica la habilidad. Por defecto: AplicarEfectos en cada afectado con la misma tirada.</summary>
    protected virtual void Resolver(SimBatalla b, SimUnidad objetivo, int tirada)
    {
      foreach (SimUnidad t in Afectados(b, objetivo))
      {
        if (t == null || !t.Viva) continue;
        if (b.ResisteMagia(this, t)) continue;
        AplicarEfectos(b, t, Duenio.EsIA ? b.D20(Duenio) : tirada);
      }
    }

    /// <summary>Efecto sobre un objetivo (EjecutarEfectosHabilidad / AplicarEfectosHabilidad del juego).</summary>
    public abstract void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada);

    /// <summary>Habilidad.AplicarDebuffEsfuerzo: -PA máx y -2 Defensa por PA esforzado, 2 turnos.</summary>
    protected void AplicarEsfuerzo(int esfuerzo)
    {
      Duenio.AplicarBuff(new SimBuff { Nombre = "Esfuerzo", EsDebuff = true, Duracion = 2, Stackeable = true }
        .Con(Stat.APMax, -esfuerzo).Con(Stat.Defensa, -2 * esfuerzo));
    }

    // ---------- Valor esperado (para la IA de los héroes) ----------
    /// <summary>Puntaje para que la IA de héroes elija acción. Por defecto: daño esperado aproximado.</summary>
    public virtual double Valor(SimBatalla b, SimUnidad objetivo)
    {
      return 0;
    }

    // ---------- Ayudas de reglas comunes ----------
    /// <summary>Probabilidades aproximadas (pifia, fallo, roce, golpe, crítico) de un ataque.</summary>
    public double[] Probabilidades(SimBatalla b, SimUnidad objetivo, double atributo, double bonus, double critExtra, int pifiaExtra)
    {
      var p = new double[5];
      double def = objetivo.DefensaActual();
      for (int d = 1; d <= 20; d++)
      {
        int r;
        if (Duenio.EsIA)
        {
          if (d < 2 + pifiaExtra) r = -1;
          else if (d >= 19 - critExtra) r = 3;
          else { double t = d + atributo + bonus + Duenio.ModAtaqueIAActual; r = t > def ? 2 : Math.Abs(t - def) < 0.0001 ? 1 : 0; }
        }
        else
        {
          double clima = (!EsMelee ? (b.Op.Clima == 5 ? -1 : 0) + (b.Op.TormentaNieve ? -2 : 0) : 0);
          if (d <= 1 + pifiaExtra) r = -1;
          else if (d >= 19 - critExtra - objetivo.Get(Stat.CritDadoRecibido)) r = 3;
          else { double t = d + clima + atributo + bonus + Duenio.Get(Stat.Ataque); r = t > def ? 2 : Math.Abs(t - def) < 0.0001 ? 1 : 0; }
        }

        p[r + 1] += 0.05;
      }

      return p;
    }

    /// <summary>Daño medio después de armadura/resistencia (estimación para decidir, no para resolver).</summary>
    public static double DanioMitigadoEstimado(SimUnidad obj, double danio, int tipo, bool critico, int penetracion = 0)
    {
      if (obj.Invulnerable > 0) return 0;
      double r;
      switch (tipo)
      {
        case 1:
        case 3: r = danio - Math.Max(0, obj.ArmaduraActual() - penetracion); break;
        case 2: r = critico ? danio : danio - Math.Max(0, obj.ArmaduraActual() - penetracion); break;
        case 4: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(1)); break;
        case 5: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(2)); break;
        case 6: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(3)); break;
        case 7: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(4)); break;
        case 8: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(5)); break;
        case 9: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(6)); break;
        case 11: r = SimBatalla.ResDirecta(danio, obj.ResistenciaA(7)); break;
        default: r = danio; break;
      }

      if (obj.EsEtereo && tipo < 4) r /= 2;
      r *= 1 - Math.Max(0, Math.Min(95, obj.Get(Stat.ReduccionDanioPct))) / 100.0;
      return Math.Max(0, r);
    }

    /// <summary>Valor de un daño esperado sobre un objetivo: prioriza rematar y unidades peligrosas.</summary>
    public static double PuntajeDanio(SimUnidad obj, double danioEsperado, double probMatar)
    {
      double hp = Math.Max(1, obj.HP);
      double util = Math.Min(danioEsperado, hp);
      return util + probMatar * (10 + obj.HPMax * 0.25);
    }

    // ---------- Eventos (para pasivas y reacciones) ----------
    public virtual void AlEmpezarBatalla() { }
    public virtual void AlIniciarTurnoDuenio() { }
    public virtual void AlTerminarTurnoDuenio() { }
    public virtual void AlRecibirDanio(SimUnidad causante, int danio, int tipo) { }
    /// <summary>El dueño acaba de hacer daño (Unidad.AcabaDeHacerDañoA).</summary>
    public virtual void AlHacerDanio(SimUnidad victima, int danio, int tipo, SimHabilidad hab) { }
    public virtual void AlMorirUnidad(SimUnidad muerta, SimUnidad causante) { }
    /// <summary>La unidad dueña acaba de morir (sigue en su casilla). hab = habilidad del golpe final, si la hubo.</summary>
    public virtual void AlMorirPropio(SimBatalla b, SimUnidad causante, SimHabilidad hab) { }
    public virtual void AlCambiarValentia(double antes, double despues) { }
    /// <summary>Un rival falló un ataque melee contra el dueño (reacciones tipo riposte).</summary>
    public virtual void AlSerFalladoMelee(SimBatalla b, SimUnidad atacante) { }
    /// <summary>El dueño (héroe) se movió por su cuenta (Unidad.ChequearSeMovio con movimiento voluntario).</summary>
    public virtual void AlMoverseVoluntario() { }
    /// <summary>Daño que va a recibir el dueño antes de armadura/resistencias (p. ej. Posición Firme reduce el melee).</summary>
    public virtual double ModificarDanioEntrante(SimUnidad causante, SimHabilidad hab, double danio) { return danio; }
    /// <summary>Un rival falló un ataque a distancia contra el dueño (Escudo Energético).</summary>
    public virtual void AlSerFalladoDistancia(SimBatalla b, SimUnidad atacante) { }
    /// <summary>Reacciones que interceptan golpes melee dirigidos a un aliado (Riposte).</summary>
    public virtual bool PuedeInterceptar(SimBatalla b, SimUnidad protegido, SimUnidad atacante) { return false; }
    public virtual int BonoDefensaIntercepcion() { return 0; }
    public virtual void AlInterceptar() { }
    /// <summary>null = regla normal (todo golpe físico con daño reduce 1 la armadura).</summary>
    public virtual bool? DecidirReduccionArmadura(double danioFinal) { return null; }
    /// <summary>Permite a una clase cambiar Motivado/Euforia/etc. al aplicarse.</summary>
    public virtual void ModificarBuffValentia(SimBuff b) { }
    public SimBatalla Batalla;
  }

  /// <summary>Habilidad del juego que el simulador todavía no modela: no se usa y se informa.</summary>
  public sealed class SimHabilidadSinModelo : SimHabilidad
  {
    public override bool EsPasiva => true;
    public override void AplicarEfectos(SimBatalla b, SimUnidad objetivo, int tirada) { }
  }
}
