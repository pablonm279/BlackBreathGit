// Simulador de balance - El Aliento Negro
// Batalla sin Unity: grilla, rondas, iniciativa, turnos, estados, daño, valentía y fin de batalla.
// Cada regla cita el método del juego del que sale, para poder revisarla cuando el juego cambie.

namespace SimBalance
{
  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Text;

  public class OpcionesBatalla
  {
    public int MaxRondas = 30;            // corte de seguridad: se cuenta como derrota por tiempo
    public int Clima = 1;                 // CampaignManager.intTipoClima (5 = niebla: -1 ataque a distancia)
    public bool Noche;                // combate nocturno/subterráneo (AdministradorEscenas)
    public bool TormentaNieve;            // -2 ataque a distancia
    public bool RecargasInicialesIA = true; // el juego sortea recargas iniciales de la IA
    public int RondaRefuerzos = 2;        // ronda en la que entran los refuerzos enemigos
    public bool ValentiaGlobal = true;    // reglas de Valentía Global al inicio de cada ronda
    public bool Registro;                 // guardar el log de la batalla (lento; para depurar)
    public int TipoEmboscada;
    public int Esperanza = 30;            // CampaignManager.GetEsperanzaActual (Fervor inicial de la Purificadora)
    public int TierAlientoNegro = 1;      // CampaignManager.GetTierAlientoNegro (Alma Endeble de la Purificadora)             // 0 normal, 1 emboscada enemiga (enemigos primero), 2 del jugador
  }

  public class SimBatalla
  {
    public readonly SimRng Rng;
    public readonly OpcionesBatalla Op;
    public readonly List<SimUnidad> Unidades = new List<SimUnidad>();
    public readonly List<SimUnidad> RefuerzosEnemigos = new List<SimUnidad>();
    public readonly StringBuilder Log;
    public int Ronda;
    public int IndexTurno;
    public SimUnidad Activa;
    public int Resultado = -1;            // 1 gana el jugador, 0 pierde, 2 corte por rondas
    public bool Terminada => Resultado >= 0;
    public int HuidasMoralEstaRonda;
    public int RondaRefuerzosExtra;        // Reconocimiento (Explorador) retrasa los refuerzos
    readonly SimUnidad[,,] grilla = new SimUnidad[3, 4, 6]; // [lado, x, y]
    List<SimUnidad> orden = new List<SimUnidad>();
    int sigId = 1;
    readonly DatosJuego catalogo;
    int rondaRefuerzosForzada = int.MaxValue;
    public readonly List<SimObstaculo> Obstaculos = new List<SimObstaculo>();

    // Avisos que no deberían pasar (habilidad sin modelo, etc.). Se informan una vez.
    public readonly HashSet<string> Avisos = new HashSet<string>();

    public SimBatalla(ulong semilla, OpcionesBatalla op = null, DatosJuego datos = null)
    {
      Rng = new SimRng(semilla);
      Op = op ?? new OpcionesBatalla();
      catalogo = datos;
      if (Op.Registro) Log = new StringBuilder();
    }

    public void L(string s)
    {
      Log?.Append('[').Append(Ronda).Append("] ").AppendLine(s);
    }

    // ---------- Armado ----------
    public SimUnidad Agregar(DatosUnidad d, int lado, int x = 0, int y = 0, bool refuerzo = false)
    {
      var u = new SimUnidad(d, sigId++, lado);
      SimFabrica.CrearHabilidades(this, u);
      if (refuerzo)
      {
        u.EsRefuerzo = true;
        u.EnCampo = false;
        RefuerzosEnemigos.Add(u);
        Unidades.Add(u);
        return u;
      }

      if (!Colocar(u, x, y))
      {
        Avisos.Add("No hubo lugar para " + u.Nombre + " (lado " + lado + ").");
        return null;
      }

      Unidades.Add(u);
      return u;
    }

    bool Colocar(SimUnidad u, int x, int y, bool aplicarPreferencia = true)
    {
      if (aplicarPreferencia && (x < 1 || x > 3))
      {
        // Enemigos: casilla al azar (o retaguardia si el prefab lo pide).
        if (u.Lado == 1 && u.Datos.S("siempreEnRetaguardiaInicial") != 0) x = u.Grande ? 2 : 1;
        // Héroes: columna preferida (Personaje.iPuestoDeseado, 1 atrás .. 3 frente).
        if (u.Lado == 2 && u.EsHeroe) x = (int)u.Datos.S("iPuestoDeseado", u.Datos.Clase == 1 ? 3 : 2);
      }

      var libres = new List<(int, int)>();
      for (int cx = 1; cx <= 3; cx++)
      {
        if (x >= 1 && x <= 3 && cx != x) continue;
        for (int cy = 1; cy <= 5; cy++)
        {
          if (y >= 1 && y <= 5 && cy != y) continue;
          if (grilla[u.Lado, cx, cy] == null && ObstaculoEn(u.Lado, cx, cy) == null) libres.Add((cx, cy));
        }
      }

      if (libres.Count == 0 && (x >= 1 || y >= 1)) return Colocar(u, 0, 0, false); // lo pedido estaba lleno: al azar
      if (libres.Count == 0) return false;
      var (px, py) = libres[Rng.Rango(0, libres.Count)];
      u.PosX = px;
      u.PosY = py;
      grilla[u.Lado, px, py] = u;
      u.EnCampo = true;
      return true;
    }

    public SimUnidad En(int lado, int x, int y)
    {
      if (lado < 1 || lado > 2 || x < 1 || x > 3 || y < 1 || y > 5) return null;
      SimUnidad u = grilla[lado, x, y];
      return u != null && u.Viva ? u : null;
    }

    public bool Mover(SimUnidad u, int x, int y)
    {
      if (x < 1 || x > 3 || y < 1 || y > 5) return false;
      SimUnidad otro = grilla[u.Lado, x, y];
      if ((otro != null && otro.Viva) || ObstaculoEn(u.Lado, x, y) != null) return false;
      grilla[u.Lado, u.PosX, u.PosY] = null;
      u.PosX = x;
      u.PosY = y;
      grilla[u.Lado, x, y] = u;
      return true;
    }

    // ---------- Trampas de casilla (Vigilancia, Abrojos, Zona de Control...) ----------
    public readonly List<SimTrampa> Trampas = new List<SimTrampa>();

    /// <summary>Si el daño que se está avisando en AlHacerDanio fue crítico.</summary>
    public bool GolpeCriticoActual;

    /// <summary>Mueve y dispara las trampas de la casilla de llegada (Casilla.AlEntrar). Usar en movimientos reales.</summary>
    public bool MoverConEfectos(SimUnidad u, int x, int y)
    {
      if (!Mover(u, x, y)) return false;
      DispararTrampas(u);
      return true;
    }

    public void DispararTrampas(SimUnidad u)
    {
      foreach (SimTrampa t in Trampas.ToList())
      {
        if (!u.Viva) break;
        if (t.Usos <= 0 || t.Lado != u.Lado) continue;
        if (t.Nombre == "Eco Divino")
        {
          if (Math.Abs(t.X - u.PosX) + Math.Abs(t.Y - u.PosY) > 1) continue;
          if (t.Creador == null || (t.Creador.Lado == u.Lado && u.HP >= u.HPMax)) continue;
        }
        else if (t.X != u.PosX || t.Y != u.PosY) continue;
        if (t.SoloRivales && t.Creador != null && t.Creador.Lado == u.Lado) continue;
        if (u.InmuneTrampas && !t.Favorable) continue;
        t.Usos--;
        t.Efecto?.Invoke(u);
        if (t.Usos <= 0) Trampas.Remove(t);
      }
    }

    /// <summary>Pone una trampa; como Trampa.Start, se aplica enseguida a quien esté parado ahí.</summary>
    public void ColocarTrampa(SimTrampa t)
    {
      Trampas.Add(t);
      SimUnidad u = En(t.Lado, t.X, t.Y);
      if (u != null && u.Viva && !(t.SoloRivales && t.Creador != null && t.Creador.Lado == u.Lado) && !(u.InmuneTrampas && !t.Favorable))
      {
        t.Usos--;
        t.Efecto?.Invoke(u);
        if (t.Usos <= 0) Trampas.Remove(t);
      }
    }

    public SimTrampa TrampaEn(int lado, int x, int y, string nombre)
    {
      return Trampas.FirstOrDefault(t => t.Lado == lado && t.X == x && t.Y == y && t.Nombre == nombre);
    }

    /// <summary>Intercambia dos unidades del mismo lado (p. ej. movimiento a casilla ocupada por un aliado).</summary>
    public void Intercambiar(SimUnidad a, SimUnidad b)
    {
      if (a.Lado != b.Lado) return;
      int ax = a.PosX, ay = a.PosY;
      a.PosX = b.PosX; a.PosY = b.PosY;
      b.PosX = ax; b.PosY = ay;
      grilla[a.Lado, a.PosX, a.PosY] = a;
      grilla[b.Lado, b.PosX, b.PosY] = b;
    }

    void Quitar(SimUnidad u)
    {
      if (u.PosX >= 1 && grilla[u.Lado, u.PosX, u.PosY] == u) grilla[u.Lado, u.PosX, u.PosY] = null;
    }

    public IEnumerable<SimUnidad> Vivas(int lado)
    {
      foreach (SimUnidad u in Unidades)
      {
        if (u.Lado == lado && u.EnCampo && u.Viva) yield return u;
      }
    }

    public IEnumerable<SimUnidad> Rivales(SimUnidad u)
    {
      return Vivas(u.Lado == 1 ? 2 : 1);
    }

    public IEnumerable<SimUnidad> Aliados(SimUnidad u)
    {
      return Vivas(u.Lado);
    }

    /// <summary>Casilla.CalcularDistanciaACasilla: devuelve (vertical, horizontal). Entre lados, horizontal = 7 - x1 - x2.</summary>
    public static void Distancia(SimUnidad desde, int lado, int x, int y, out int vert, out int hor)
    {
      vert = desde.PosY - y;
      hor = desde.Lado == lado ? desde.PosX - x : 7 - desde.PosX - x;
    }

    // ---------- Bucle principal ----------
    public DatosUnidad BuscarInvocacion(string id)
    {
      if (catalogo != null && catalogo.PorId.TryGetValue(id, out var d)) return d;
      Avisos.Add("El export no incluye la invocación: " + id);
      return null;
    }

    public SimUnidad Invocar(string id, int lado, int x, int y)
    {
      var d = BuscarInvocacion(id);
      if (d == null || !CeldaLibre(lado, x, y)) return null;
      var u = Agregar(d, lado, x, y);
      if (u != null) { InicializarUnidad(u); u.AP = 0; }
      return u; // No agrega un turno a mitad de ronda.
    }

    public void ConvocarRefuerzo(string id, int lado)
    {
      var d = BuscarInvocacion(id);
      if (d != null) InicializarUnidad(Agregar(d, lado, refuerzo: true));
    }

    public SimObstaculo ObstaculoEn(int lado, int x, int y) =>
      Obstaculos.Count == 0 ? null : Obstaculos.Find(o => o.Lado == lado && o.X == x && o.Y == y);

    public bool CeldaLibre(int lado, int x, int y) => x >= 1 && x <= 3 && y >= 1 && y <= 5
      && En(lado, x, y) == null && ObstaculoEn(lado, x, y) == null;

    public void GolpearObstaculo(SimObstaculo o, SimUnidad atacante, double danio)
    {
      o.Vida -= Math.Max(0, danio - o.Dureza);
      if (o.Vida <= 0) Obstaculos.Remove(o);
      int castigo = Rng.Rango(1, 5) + (int)o.Creador.Get(Stat.Poder) + (o.Nivel > 2 ? 2 : 0);
      if (atacante.TieneTag("Nomuerto") || atacante.TieneTag("Etereo")) castigo *= 2;
      RecibirDanio(atacante, castigo, 11, false, null, null, sinBonusElemental: true);
    }

    public void AdelantarEntradaRefuerzos() { rondaRefuerzosForzada = Ronda + 1; }

    void InicializarUnidad(SimUnidad u)
    {
      if (u.EsIA && Op.RecargasInicialesIA)
      {
        foreach (SimHabilidad h in u.Habilidades)
        {
          h.CooldownActual = h.TirarCooldownInicial(Rng);
          h.ConservarPrimerTick = h.CooldownActual > 0;
        }
      }
      foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlEmpezarBatalla();
    }

    public int Jugar()
    {
      foreach (SimUnidad u in Unidades.ToList())
      {
        // El juego aplica Oscuridad a las unidades colocadas, no a futuros refuerzos/invocaciones.
        // Son cambios que Salmo y otros efectos no pueden quitar.
        if (Op.Noche && u.EnCampo && u.Datos.Clase != 4 && u.Datos.S("inmunidad_Oscuridad") == 0)
        {
          u.Sumar(Stat.TSMental, -2);
          u.Sumar(Stat.Ataque, -1);
          u.Sumar(Stat.ResNecro, -2);
        }
        InicializarUnidad(u);
      }

      ChequearFin();
      while (!Terminada)
      {
        Ronda++;
        if (Ronda > Op.MaxRondas)
        {
          Resultado = 2;
          break;
        }

        NuevaRonda();
        for (IndexTurno = 0; IndexTurno < orden.Count && !Terminada; IndexTurno++)
        {
          SimUnidad u = orden[IndexTurno];
          if (!u.Viva || !u.EnCampo) continue;
          JugarTurno(u);
          ChequearFin();
        }
      }

      return Resultado;
    }

    void NuevaRonda()
    {
      HuidasMoralEstaRonda = 0;
      Obstaculos.RemoveAll(o => --o.Duracion <= 0);
      // Refuerzos enemigos (BattleManager: delayRefuerzo; si el lado queda vacío entran antes).
      if (RefuerzosEnemigos.Count > 0 && (Ronda >= Math.Min(Op.RondaRefuerzos + RondaRefuerzosExtra, rondaRefuerzosForzada) || !Vivas(1).Any()))
      {
        foreach (SimUnidad r in RefuerzosEnemigos.ToList())
        {
          if (Colocar(r, 0, 0))
          {
            RefuerzosEnemigos.Remove(r);
            L("Entra refuerzo " + r);
          }
        }
      }

      // BattleManager.EstablecerOrdenPorIniciativa: la iniciativa se tira en la ronda 1 y el orden queda fijo.
      bool primera = Ronda == 1;
      var lista = Unidades.Where(x => x.Viva && x.EnCampo).ToList();
      foreach (SimUnidad u in lista)
      {
        if (primera || !u.IniciativaTirada)
        {
          u.IniciativaActual = Rng.D20() + u.Get(Stat.Iniciativa);
          u.IniciativaTirada = true;
        }
      }

      if (primera && (Op.TipoEmboscada == 1 || Op.TipoEmboscada == 2))
      {
        int ladoPrimero = Op.TipoEmboscada == 1 ? 1 : 2;
        orden = lista.OrderBy(x => x.Lado == ladoPrimero ? 0 : 1).ThenByDescending(x => x.IniciativaActual).ToList();
      }
      else
      {
        orden = lista.OrderByDescending(x => x.IniciativaActual).ToList();
      }

      if (Op.ValentiaGlobal) ReglasValentiaGlobal();
    }

    /// <summary>Coordinar: true si la unidad todavía no actuó esta ronda.</summary>
    public bool TodaviaNoActuo(SimUnidad a)
    {
      int i = orden.IndexOf(a);
      return i > IndexTurno;
    }

    /// <summary>Coordinar: la unidad pasa a actuar inmediatamente después del turno actual.</summary>
    public void ActuarAhora(SimUnidad a)
    {
      int i = orden.IndexOf(a);
      if (i <= IndexTurno) return;
      orden.RemoveAt(i);
      orden.Insert(IndexTurno + 1, a);
    }

    // ---------- Turno ----------
    void JugarTurno(SimUnidad u)
    {
      Activa = u;
      u.TurnosJugados++;
      if (!ArrancarTurno(u))
      {
        TerminarTurno(u);
        return;
      }

      if (u.EsIA) SimIA.JugarTurnoIA(this, u);
      else SimIA.JugarTurnoHeroe(this, u);
      if (u.Viva) TerminarTurno(u);
    }

    /// <summary>Unidad.ArrancaTurnoEstaUnidad. Devuelve false si la unidad no puede actuar (murió por estados).</summary>
    bool ArrancarTurno(SimUnidad u)
    {
      u.DefensaAtaquesRepetidos = 0;
      u.AP = u.APMax + u.APModificador;
      u.APModificador = 0;

      if (u.Ardiendo > 0 && !u.TieneTag("Etereo"))
      {
        RecibirDanio(u, 2 * u.Ardiendo, 4, false, null, null, sinBonusElemental: true);
        u.Ardiendo = Math.Max(0, u.Ardiendo - 1);
        if (!u.Viva) return false;
      }

      if (u.Congelado > 0) { u.AP -= u.Congelado; u.Congelado--; }
      if (u.Aturdido > 0) { u.AP = 0; u.Aturdido--; }
      if (u.Inmovil > 0) u.Inmovil--;
      if (u.Sangrado > 0 && !u.TieneTag("Etereo") && !u.TieneTag("Nomuerto"))
      {
        double antes = u.HPMax;
        u.Sumar(Stat.HPMax, -u.Sangrado * 2);
        u.MaxHPPerdidoPorSangrado += Math.Max(0, antes - u.HPMax);
        if (u.HP > u.HPMax) RecibirDanio(u, u.HP - u.HPMax, 10, false, null, null, sinBonusElemental: true);
        u.Sangrado--;
        if (!u.Viva) return false;
      }

      if (u.Veneno > 0 && !u.TieneTag("Etereo") && !u.TieneTag("Nomuerto"))
      {
        RecibirDanio(u, Math.Max(1, u.Veneno), 10, false, null, null, sinBonusElemental: true);
        if (!u.Viva) return false;
        if (TiradaSalvacion(u, 1, 7 + u.Veneno)) AplicarEstado(u, EstadoSim.Veneno, 1, null);
        else u.Veneno = 0;
      }

      if (u.Volador) u.Volando = true;
      if (u.Invulnerable > 0) u.Invulnerable--;
      if (u.RegeneraVida > 0) Curar(u, u.RegeneraVida, false, null);
      if (u.Condenado > 0)
      {
        u.CondenadoSeguidos++;
        if (u.CondenadoSeguidos >= 10)
        {
          u.Condenado = 0;
          u.CondenadoSeguidos = 0;
          RecibirDanio(u, Math.Max(u.HP + 1, u.HPMax * 10), 10, false, null, null, sinBonusElemental: true);
        }
        else
        {
          u.Condenado--;
          if (u.Condenado < 1)
          {
            double pct = 0.10 * u.CondenadoSeguidos;
            u.Condenado = 0;
            u.CondenadoSeguidos = 0;
            RecibirDanio(u, u.HPMax * pct, 10, false, null, null, sinBonusElemental: true);
          }
        }

        if (!u.Viva) return false;
      }
      else
      {
        u.CondenadoSeguidos = 0;
      }

      if (u.RegeneraArmadura > 0 && u.ArmaduraRota > 0) u.ArmaduraRota -= Math.Min(u.ArmaduraRota, u.RegeneraArmadura);

      foreach (SimTrampa t in Trampas.Where(t => t.Creador == u).ToList())
      {
        if (t.Duracion > 0 && --t.Duracion == 0) Trampas.Remove(t);
      }

      // Unidad.ChequearTrampaPersistenteenCasilla
      foreach (SimTrampa t in Trampas.Where(t => t.Persistente && t.Lado == u.Lado && t.X == u.PosX && t.Y == u.PosY).ToList())
      {
        if (!u.Viva || (u.InmuneTrampas && !t.Favorable) || (t.SoloRivales && t.Creador != null && t.Creador.Lado == u.Lado)) continue;
        t.Usos--;
        t.Efecto?.Invoke(u);
        if (t.Usos <= 0) Trampas.Remove(t);
      }

      if (!u.Viva) return false;
      foreach (SimBuff b in u.Buffs.ToList()) b.AlIniciarTurno?.Invoke(u);
      foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlIniciarTurnoDuenio();

      // Unidad.ReducirCooldowns (la recarga inicial sorteada no baja en el primer turno).
      foreach (SimHabilidad h in u.Habilidades)
      {
        if (h.ConservarPrimerTick) { h.ConservarPrimerTick = false; continue; }
        if (h.CooldownActual > 0) h.CooldownActual--;
      }

      return u.Viva;
    }

    /// <summary>Unidad.TerminaTurnoEstaUnidad.</summary>
    void TerminarTurno(SimUnidad u)
    {
      if (!u.Viva) return;
      foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlTerminarTurnoDuenio();
      foreach (SimBuff b in u.Buffs.ToList()) { if (!u.Viva) return; b.AlTerminarTurno?.Invoke(u); }   // reacciones tipo 5
      if (!u.Viva) return;
      u.ReducirDuracionBuffs();
      if (u.Silenciado > 0) u.Silenciado--;
      // ControlarSiEsDescanso: terminar con todos los PA da Descansado (+1 PA máx, +3 iniciativa) y +2 Valentía.
      if (u.AP >= u.APMax && u.AccionesEnTurno == 0)
      {
        u.AplicarBuff(new SimBuff { Nombre = "Descansado", Duracion = 1 }.Con(Stat.Iniciativa, 3).Con(Stat.APMax, 1));
        SumarValentia(u, 2);
      }

      u.AccionesEnTurno = 0;
    }

    // ---------- Fin de batalla ----------
    /// <summary>BattleManager.ChequearFinBatalla.</summary>
    public void ChequearFin()
    {
      if (Terminada) return;
      bool sinEnemigos = !Vivas(1).Any() && RefuerzosEnemigos.Count == 0;
      bool sinJugador = !Vivas(2).Any();
      if (sinJugador) Resultado = 0;
      else if (sinEnemigos) Resultado = 1;
    }

    // ---------- Tiradas ----------
    /// <summary>
    /// Habilidad.TiradaAtaque (héroes) e IAHabilidad.TiradaAtaque (IA). -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 crítico.
    /// </summary>
    public int TiradaAtaque(SimHabilidad hab, SimUnidad atacante, SimUnidad objetivo, int tirada, double atributo, double bonusHabilidad,
      double critExtra, int pifiaExtra = 0)
    {
      double defensa = objetivo.DefensaActual();
      double umbralCritico = 19 - critExtra - objetivo.Get(Stat.CritDadoRecibido);
      if (atacante.Escondido > 0 && atacante.EsIA) atacante.Escondido = 0;

      if (atacante.EsIA)
      {
        // IAHabilidad: pifia si d20 < 2 + extra; el crítico ignora el bonus de daño recibido.
        double limitePifia = 2 + pifiaExtra;
        umbralCritico = 19 - critExtra;
        if (tirada < limitePifia) return -1;
        if (tirada >= umbralCritico) return 3;
        double total = tirada + atributo + bonusHabilidad + atacante.ModAtaqueIAActual;
        return Resultado3(total, defensa);
      }

      // Héroe: clima a distancia, pifia (d20 <= 1 + extra), crítico, luego total vs defensa.
      double dado = tirada;
      double conClima = tirada;
      if (!hab.EsMelee)
      {
        if (Op.Clima == 5) conClima -= 1;
        if (Op.TormentaNieve) conClima -= 2;
      }

      int umbralPifia = 1 + pifiaExtra;
      if (dado <= umbralPifia)
      {
        if (!hab.PifiaValentiaAplicadaEnUso)
        {
          SumarValentia(atacante, -1);
          hab.PifiaValentiaAplicadaEnUso = true;
        }

        if (atacante.AP > 0) atacante.AP -= 1;
        return -1;
      }

      if (dado >= umbralCritico) return 3;
      double totalH = conClima + atributo + bonusHabilidad + atacante.Get(Stat.Ataque);
      return Resultado3(totalH, defensa);
    }

    static int Resultado3(double total, double defensa)
    {
      if (total > defensa) return 2;
      if (Math.Abs(total - defensa) < 0.0001) return 1;
      return 0;
    }

    /// <summary>Unidad.FalloAtaqueRecibido: avisa a las reacciones del objetivo (riposte, etc.).</summary>
    public void FalloAtaque(SimUnidad objetivo, SimUnidad atacante, bool melee)
    {
      if (objetivo == null || !objetivo.Viva) return;
      if (!melee)
      {
        foreach (SimHabilidad h in objetivo.Habilidades.ToList()) h.AlSerFalladoDistancia(this, atacante);
        return;
      }

      foreach (SimHabilidad h in objetivo.Habilidades.ToList()) h.AlSerFalladoMelee(this, atacante);
    }

    /// <summary>Unidad.TiradaSalvacion: true = NO se salva. tipo 1 Fortaleza, 2 Reflejos, 3 Mental.</summary>
    public bool TiradaSalvacion(SimUnidad u, int tipo, double dificultad)
    {
      double d = D20(u) + u.AtributoTS(tipo);
      return dificultad > d;
    }

    /// <summary>Unidad.IntentarResistenciaEstado: true si resiste (por % de resistencia a estados).</summary>
    public bool ResisteEstado(SimUnidad u)
    {
      double chance = Math.Max(0, Math.Min(100, u.Get(Stat.ResEstadosPct)));
      if (chance <= 0) return false;
      return Rng.Rango(1, 101) <= chance;
    }

    /// <summary>Resistencia mágica % (origenMagico): true si el objetivo resiste la habilidad.</summary>
    public bool ResisteMagia(SimHabilidad h, SimUnidad u)
    {
      if (!h.OrigenMagico) return false;
      double chance = Math.Max(0, Math.Min(100, u.Get(Stat.ResMagicaPct)));
      return chance > 0 && Rng.Rango(1, 101) <= chance;
    }

    /// <summary>SuerteCombate: con Buena/Mala Suerte se tiran dos grupos y se queda el mejor/peor.</summary>
    public int ModoSuerte(SimUnidad u)
    {
      if (u == null) return 0;
      bool buena = u.TieneBuff("Buena Suerte"), mala = u.TieneBuff("Mala Suerte");
      return buena == mala ? 0 : buena ? 1 : -1;
    }

    public int TirarDanio(SimUnidad autor, int cantidad, int caras)
    {
      if (cantidad <= 0 || caras <= 0) return 0;
      int a = Rng.Dados(cantidad, caras);
      int m = ModoSuerte(autor);
      if (m == 0) return a;
      int c = Rng.Dados(cantidad, caras);
      return m > 0 ? Math.Max(a, c) : Math.Min(a, c);
    }

    /// <summary>SuerteCombate.TirarD20.</summary>
    public int D20(SimUnidad u)
    {
      int a = Rng.D20();
      int m = ModoSuerte(u);
      if (m == 0) return a;
      int c = Rng.D20();
      return m > 0 ? Math.Max(a, c) : Math.Min(a, c);
    }

    // ---------- Estados ----------
    public void AplicarEstado(SimUnidad u, EstadoSim e, int stacks, SimUnidad origen)
    {
      if (u == null || !u.Viva) return;
      if (stacks > 0 && ResisteEstado(u)) return;
      switch (e)
      {
        case EstadoSim.Ardiendo: if (u.Ardiendo > -1) u.Ardiendo = Math.Max(0, u.Ardiendo + stacks); break;
        case EstadoSim.Veneno: if (u.Veneno > -1) u.Veneno = Math.Max(0, u.Veneno + stacks); break;
        case EstadoSim.Congelado: if (u.Congelado > -1) u.Congelado = Math.Max(0, u.Congelado + stacks); break;
        case EstadoSim.Sangrado: if (u.Sangrado > -1) u.Sangrado = Math.Max(0, u.Sangrado + stacks); break;
        case EstadoSim.Acido: if (u.Acido > -1) u.Acido = Math.Max(0, u.Acido + stacks); break;
        case EstadoSim.Aturdido: if (u.Aturdido > -1 && u.Aturdido < stacks) u.Aturdido = stacks; break;
        case EstadoSim.Inmovil: if (u.Inmovil > -1 && u.Inmovil < stacks) u.Inmovil = stacks; break;
        case EstadoSim.Silenciado: if (stacks > u.Silenciado) u.Silenciado = stacks; break;
        case EstadoSim.Evasion: u.Evasion = Math.Max(0, u.Evasion + stacks); break;
        case EstadoSim.Invulnerable: u.Invulnerable = Math.Max(u.Invulnerable, stacks); break;
        case EstadoSim.Escudado: u.Escudado = Math.Max(0, u.Escudado + stacks); break;
        case EstadoSim.RegeneraVida: u.RegeneraVida = Math.Max(u.RegeneraVida, stacks); break;
        case EstadoSim.APModificador: u.APModificador += stacks; break;
        case EstadoSim.ResistenciasReducidas: u.ResistenciasReducidas += stacks; break;
        case EstadoSim.Condenado: u.Condenado = Math.Max(u.Condenado, stacks); break;
      }
    }

    // ---------- Daño ----------
    /// <summary>
    /// Unidad.RecibirDanio. tipo: 1 cortante, 2 perforante, 3 contundente, 4 fuego, 5 hielo, 6 rayo, 7 ácido, 8 arcano,
    /// 9 necro, 10 verdadero, 11 divino. Devuelve el daño final aplicado.
    /// </summary>
    public int RecibirDanio(SimUnidad obj, double danio, int tipo, bool critico, SimUnidad causante, SimHabilidad hab,
      bool ignoraArmadura = false, bool sinBonusElemental = false, int penetracionHabilidad = 0)
    {
      if (obj == null || !obj.Viva) return 0;
      if (obj.Invulnerable > 0) return 0;
      if (causante != null && causante != obj && danio > 0)
        foreach (SimHabilidad h in obj.Habilidades) danio = h.ModificarDanioEntrante(causante, hab, danio);   // overrides de Unidad.RecibirDanio
      if (critico && causante != null && causante != obj && danio > 0)
        danio *= Math.Max(0, 1 + causante.Get(Stat.CritDanioPct) / 100.0);   // ModificadoresArmaUnidad.AjustarDanioEntrante
      if (obj.Escondido == 1) obj.Escondido = 0;
      if (obj.Congelado > 0 && tipo != 5)
      {
        obj.Congelado--;
        if (tipo == 4) obj.Congelado = 0;
      }

      if (obj.Ardiendo > 0 && tipo == 5) obj.Ardiendo = 0;

      double armadura = obj.ArmaduraActual();
      int pen = penetracionHabilidad + (causante != null ? (int)Math.Max(0, causante.Get(Stat.PenetracionArmadura)) : 0);
      double armaduraEf = armadura - pen;
      if (armaduraEf < 0 || ignoraArmadura) armaduraEf = 0;

      double final = 0;
      bool resistencia = false;
      int sangradoCrit = 0, ardiendoCrit = 0, congeladoCrit = 0, acidoCrit = 0;
      bool aturdidoCrit = false, resRedCrit = false, apCrit = false, condenaCrit = false;
      switch (tipo)
      {
        case 1:
          final = danio - armaduraEf;
          if (critico) sangradoCrit = (int)(danio / 4);
          ReducirArmaduraPorGolpe(obj, final);
          break;
        case 2:
          final = critico ? danio : danio - armaduraEf;
          ReducirArmaduraPorGolpe(obj, final);
          break;
        case 3:
          final = danio - armaduraEf;
          if (critico) apCrit = true;
          ReducirArmaduraPorGolpe(obj, final);
          break;
        case 4: final = ResDirecta(danio, obj.ResistenciaA(1)); resistencia = true; if (critico) ardiendoCrit = (int)(final / 3); break;
        case 5: final = ResDirecta(danio, obj.ResistenciaA(2)); resistencia = true; if (critico) congeladoCrit = (int)(final / 4); break;
        case 6: final = ResDirecta(danio, obj.ResistenciaA(3)); resistencia = true; if (critico) aturdidoCrit = true; break;
        case 7: final = ResDirecta(danio, obj.ResistenciaA(4)); resistencia = true; if (critico) acidoCrit = (int)(final / 5); break;
        case 8: final = ResDirecta(danio, obj.ResistenciaA(5)); resistencia = true; if (critico) resRedCrit = true; break;
        case 9:
          final = ResDirecta(danio, obj.ResistenciaA(6));
          resistencia = true;
          if (critico && Rng.Rango(0, 100) < final / 2) final = obj.HPMax + 1;
          break;
        case 10: final = danio; break;
        case 11: final = ResDirecta(danio, obj.ResistenciaA(7)); resistencia = true; if (critico) condenaCrit = true; break;
        default: final = danio; break;
      }

      _ = resistencia;
      if (obj.EsEtereo && tipo < 4) final /= 2;
      if (obj.Barrera > 0 && final > 0)
      {
        double bloqueado = Math.Min(final, obj.Barrera);
        obj.Barrera -= bloqueado;
        final -= bloqueado;
      }

      if (final < 0) final = 0;
      if (obj.Escudado > 0 && causante != null && Rng.Rango(1, 101) <= 10 * obj.Escudado)
      {
        final = 0;
        obj.Escudado--;
      }

      if (final > 0)
      {
        obj.Volando = false;
        obj.Evasion = 0;
        if (causante != null && critico) SumarValentia(causante, 1);   // OcasionoDanioaEnemigo: crítico +1 Valentía
      }

      int bonus = 0;
      if (causante != null && !sinBonusElemental) bonus = BonusElemental(obj, causante);
      int total = (int)final + bonus;

      // AplicarMitigacionDefensivaAlDanioRecibido
      if (total > 0 && tipo != 10)
      {
        if (critico && obj.Get(Stat.AumentoCritRecibidoPct) > 0) total += Redondear(total * obj.Get(Stat.AumentoCritRecibidoPct) / 100.0);
        double rc = Math.Max(0, Math.Min(95, obj.Get(Stat.ReduccionCritPct)));
        if (critico && rc > 0) total -= Redondear(total * rc / 100.0);
        double rg = Math.Max(0, Math.Min(95, obj.Get(Stat.ReduccionDanioPct)));
        if (rg > 0) total -= Redondear(total * rg / 100.0);
        if (total < 0) total = 0;
      }

      bool muere = obj.HP - total < 1;
      double hpAntes = obj.HP;
      obj.HP -= total;
      obj.DanioRecibido += Math.Min(total, Math.Max(0, hpAntes));
      if (causante != null)
      {
        double efectivo = Math.Min(total, Math.Max(0, hpAntes));
        causante.DanioHecho += efectivo;
        if (hab != null)
        {
          causante.DanioPorHabilidad.TryGetValue(hab.Tipo, out double acc);
          causante.DanioPorHabilidad[hab.Tipo] = acc + efectivo;
        }

        if (total > 0) obj.UltimoAtacante = causante;
      }

      // Espinas: el atacante recibe daño plano + % del daño físico recibido.
      if (causante != null && causante != obj && total > 0 && tipo >= 1 && tipo <= 3)
      {
        int espinas = (int)obj.Get(Stat.EspinasPlano) + Redondear(total * obj.Get(Stat.EspinasPct) / 100.0);
        if (espinas > 0) RecibirDanio(causante, espinas, 10, false, obj, null, sinBonusElemental: true);
      }

      L(obj + " recibe " + total + (critico ? "!" : "") + " (tipo " + tipo + ") de " + (causante?.ToString() ?? "estado") + " -> " + obj.HP.ToString("0"));

      if (critico && !muere)
      {
        if (sangradoCrit > 0) AplicarEstado(obj, EstadoSim.Sangrado, sangradoCrit, causante);
        if (apCrit && !ResisteEstado(obj)) obj.APModificador -= 1;
        if (ardiendoCrit > 0) AplicarEstado(obj, EstadoSim.Ardiendo, ardiendoCrit, causante);
        if (congeladoCrit > 0) AplicarEstado(obj, EstadoSim.Congelado, congeladoCrit, causante);
        if (aturdidoCrit) AplicarEstado(obj, EstadoSim.Aturdido, 1, causante);
        if (acidoCrit > 0) AplicarEstado(obj, EstadoSim.Acido, acidoCrit, causante);
        if (resRedCrit && !ResisteEstado(obj)) obj.ResistenciasReducidas += 1;
        if (condenaCrit && final > 0 && TiradaSalvacion(obj, 3, 17) && !ResisteEstado(obj))
        {
          obj.AplicarBuff(new SimBuff { Nombre = "Condenado", EsDebuff = true }.Con(Stat.Ataque, -1).Con(Stat.ResDivino, -5));
        }
      }

      if (critico && total > 0) SumarValentia(obj, -1);

      foreach (SimHabilidad h in obj.Habilidades.ToList())
      {
        if (obj.Viva && total > 0) h.AlRecibirDanio(causante, total, tipo);
      }

      if (causante != null && total > 0 && causante != obj)
      {
        GolpeCriticoActual = critico;
        foreach (SimHabilidad h in causante.Habilidades.ToList()) h.AlHacerDanio(obj, total, tipo, hab);
      }

      if (obj.HP < 1) { habUltimoGolpe = hab; Morir(obj, causante); }
      return total;
    }

    static int Redondear(double v)
    {
      return (int)Math.Round(v, MidpointRounding.ToEven);
    }

    /// <summary>Unidad.AplicarResistenciaElementalDirecta: 1 punto = 5%, tope ±75%.</summary>
    /// <summary>Unidad.ReducirArmaduraPorGolpe (las clases pueden cambiar el umbral, p. ej. Acorazado).</summary>
    void ReducirArmaduraPorGolpe(SimUnidad obj, double final)
    {
      foreach (SimHabilidad h in obj.Habilidades.ToList())
      {
        bool? r = h.DecidirReduccionArmadura(final);
        if (r.HasValue)
        {
          if (r.Value) obj.ArmaduraRota++;
          return;
        }
      }

      if (final > 0) obj.ArmaduraRota++;
    }

    public static double ResDirecta(double danio, double puntos)
    {
      if (danio <= 0) return danio;
      double pct = Math.Max(-75, Math.Min(75, puntos * 5));
      if (Math.Abs(pct) < 0.0001) return danio;
      double r = Math.Floor(danio * (1 - pct / 100) + 0.5);
      return pct > 0 ? Math.Max(1, r) : Math.Max(danio + 1, r);
    }

    /// <summary>Daño elemental adicional del atacante (bonusdam_X = 1dX), Unidad.CalcularDanioBonusElemental.</summary>
    int BonusElemental(SimUnidad obj, SimUnidad c)
    {
      int total = 0;
      total += UnBonus(obj, c, Stat.BonusAcido, 7);
      total += UnBonus(obj, c, Stat.BonusArcano, 8);
      total += UnBonus(obj, c, Stat.BonusFuego, 4);
      total += UnBonus(obj, c, Stat.BonusHielo, 5);
      total += UnBonus(obj, c, Stat.BonusNecro, 9);
      total += UnBonus(obj, c, Stat.BonusRayo, 6);
      total += UnBonus(obj, c, Stat.BonusDivino, 11);
      return total;
    }

    int UnBonus(SimUnidad obj, SimUnidad c, Stat s, int tipo)
    {
      int dx = (int)c.Get(s);
      if (dx <= 0) return 0;
      int d = Rng.Dados(1, dx);
      double f;
      switch (tipo)
      {
        case 4: f = ResDirecta(d, obj.ResistenciaA(1)); break;
        case 5: f = ResDirecta(d, obj.ResistenciaA(2)); break;
        case 6: f = ResDirecta(d, obj.ResistenciaA(3)); break;
        case 7: f = ResDirecta(d, obj.ResistenciaA(4)); break;
        case 8: f = ResDirecta(d, obj.ResistenciaA(5)); break;
        case 9: f = ResDirecta(d, obj.ResistenciaA(6)); break;
        case 11: f = ResDirecta(d, obj.ResistenciaA(7)); break;
        default: f = d; break;
      }

      return (int)Math.Max(0, f);
    }

    /// <summary>Unidad.RecibirCuracion.</summary>
    public double Curar(SimUnidad u, double curacion, bool magica, SimUnidad origen)
    {
      if (u == null || !u.Viva) return 0;
      double cura = curacion - Math.Max(u.Sangrado, 0) * 2;
      if (cura < 0) cura = 0;
      if (u.Sangrado > 0) u.Sangrado = Math.Max(0, u.Sangrado - (int)(curacion / 2));
      if (cura <= 0 || u.HP >= u.HPMax) return 0;
      double antes = u.HP;
      u.HP = Math.Min(u.HPMax, u.HP + (int)cura);
      double real = u.HP - antes;
      if (origen != null) origen.CuracionHecha += real;
      return real;
    }

    SimHabilidad habUltimoGolpe;

    /// <summary>Muerte forzada (p. ej. la Pústula que explota).</summary>
    public void Matar(SimUnidad u, SimUnidad causante = null)
    {
      if (!u.Viva) return;
      habUltimoGolpe = null;
      Morir(u, causante);
    }

    void Morir(SimUnidad u, SimUnidad causante)
    {
      u.HP = 0;
      u.RondaCaida = Ronda;
      SimHabilidad habGolpe = habUltimoGolpe;
      habUltimoGolpe = null;
      foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlMorirPropio(this, causante, habGolpe);   // reacciones al morir del propio caído (antes de sacarlo de la grilla)
      Quitar(u);
      L(u + " cae");
      if (causante != null && causante.Lado != u.Lado)
      {
        causante.Bajas++;
        SumarValentia(causante, 2);   // AcabaDeMatarUnidad
      }

      // UnidadMuere: si cae un aliado del jugador, los demás pierden 3 de Valentía (1 si era IA aliada).
      if (u.Lado == 2)
      {
        int perdida = u.EsIA ? -1 : -3;
        foreach (SimUnidad a in Vivas(2).ToList()) SumarValentia(a, perdida);
      }

      foreach (SimUnidad x in Unidades)
      {
        if (!x.Viva) continue;
        foreach (SimHabilidad h in x.Habilidades.ToList()) h.AlMorirUnidad(u, causante);
      }

      ChequearFin();
    }

    public void Retirar(SimUnidad u)
    {
      u.Retirada = true;
      u.RondaCaida = Ronda;
      Quitar(u);
      ChequearFin();
    }

    // ---------- Valentía (solo héroes) ----------
    /// <summary>Unidad.SumarValentia + ChequearBuffsDeValentia.</summary>
    public void SumarValentia(SimUnidad u, int cant)
    {
      if (u == null || u.EsIA || cant == 0 || !u.Viva) return;
      double ini = u.Valentia;
      double fin = Math.Min(u.Get(Stat.ValMax), ini + cant);
      if (SimFabrica.ValentiaNoNegativa(u) && fin < 0) fin = 0;   // Caballero: Coraje Inquebrantable
      if (Math.Abs(fin - ini) < 0.0001) return;
      Umbral(u, ini, fin, 3, "Motivado", b => b.Con(Stat.TSMental, 2).Con(Stat.TSFortaleza, 1).Con(Stat.TSReflejos, 1), true);
      Umbral(u, ini, fin, 5, "Euforia", b => b.Con(Stat.Fuerza, 1).Con(Stat.Poder, 1).Con(Stat.Agilidad, 1), true);
      Umbral(u, ini, fin, -3, "Desmotivado", b => b.Con(Stat.TSMental, -2).Con(Stat.TSFortaleza, -1).Con(Stat.TSReflejos, -1), false);
      Umbral(u, ini, fin, -5, "Desesperanzado", b => b.Con(Stat.Fuerza, -1).Con(Stat.Poder, -1).Con(Stat.Agilidad, -1), false);
      u.Valentia = fin;
      foreach (SimHabilidad h in u.Habilidades.ToList()) h.AlCambiarValentia(ini, fin);
    }

    static void Umbral(SimUnidad u, double ini, double fin, int umbral, string nombre, Action<SimBuff> config, bool positivo)
    {
      bool antes = positivo ? ini >= umbral : ini <= umbral;
      bool ahora = positivo ? fin >= umbral : fin <= umbral;
      if (!antes && ahora)
      {
        var b = new SimBuff { Nombre = nombre, EsDebuff = !positivo };
        config(b);
        foreach (SimHabilidad h in u.Habilidades.ToList()) h.ModificarBuffValentia(b);
        u.AplicarBuff(b);
      }
      else if (antes && !ahora)
      {
        u.RemoverBuff(nombre);
      }
    }

    /// <summary>BattleManager.AplicarReglasValourGlobalInicioRonda.</summary>
    void ReglasValentiaGlobal()
    {
      var heroes = Vivas(2).Where(x => !x.EsIA).ToList();
      if (heroes.Count == 0) return;
      double pct = Math.Max(0, Math.Min(100, 50 + heroes.Average(x => x.Valentia) * 8));
      if (pct >= 90)
      {
        foreach (SimUnidad h in heroes)
        {
          h.RemoverBuff("Valentía Global Muy Alta");
          h.AplicarBuff(new SimBuff { Nombre = "Valentía Global Muy Alta", Duracion = 1 }.Con(Stat.DanioPct, 15));
          h.RemoverBuff("Valentía Global Alta");
          h.AplicarBuff(new SimBuff { Nombre = "Valentía Global Alta", Duracion = 1 }.Con(Stat.APMax, 1));
        }

        return;
      }

      if (pct >= 70)
      {
        foreach (SimUnidad h in heroes)
        {
          h.RemoverBuff("Valentía Global Alta");
          h.AplicarBuff(new SimBuff { Nombre = "Valentía Global Alta", Duracion = 1 }.Con(Stat.APMax, 1));
        }

        return;
      }

      if (pct < 40)
      {
        bool muyBaja = pct < 15;
        foreach (SimUnidad h in heroes)
        {
          if (!h.Viva) continue;
          int dc = Math.Max(8, Math.Min(22, 15 - (int)Math.Round(h.Valentia)));
          if (!TiradaSalvacion(h, 3, dc)) continue;
          if (muyBaja && HuidasMoralEstaRonda < 1)
          {
            HuidasMoralEstaRonda++;
            L(h + " huye por moral");
            Retirar(h);
            continue;
          }

          h.RemoverBuff("Dudando");
          h.AplicarBuff(new SimBuff { Nombre = "Dudando", EsDebuff = true, Duracion = 1 }.Con(Stat.DanioPct, -10).Con(Stat.Defensa, -1));
        }
      }
    }
  }

  /// <summary>Trampa en una casilla (TrampaCasilla del juego). Duracion en turnos del creador (-1 = sin límite).</summary>
  public sealed class SimObstaculo
  {
    public SimUnidad Creador;
    public int Lado, X, Y, Nivel, Duracion;
    public double Vida, Dureza;
  }

  public class SimTrampa
  {
    public string Nombre = "";
    public int Lado, X, Y;
    public SimUnidad Creador;
    public int Usos = 1;
    public int Duracion = -1;
    public bool SoloRivales = true;
    public bool Persistente;          // se aplica también al empezar el turno de quien esté encima
    public bool Favorable;            // ignora la inmunidad a trampas
    public Action<SimUnidad> Efecto;
  }

  public enum EstadoSim
  {
    Ardiendo, Veneno, Congelado, Sangrado, Acido, Aturdido, Inmovil, Silenciado, Evasion, Invulnerable, Escudado,
    RegeneraVida, APModificador, ResistenciasReducidas, Condenado
  }
}
