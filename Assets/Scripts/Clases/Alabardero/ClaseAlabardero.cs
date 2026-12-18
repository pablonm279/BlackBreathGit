using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public sealed class AparienciaAlternativaAlabardero : AparienciaAlternativaUnidad
{
  public Sprite poseFirme;
  public Sprite poseZonaControl;
  public Sprite poseFanfarronear;
  public Sprite poseGolpeDeAsta;
  public Sprite posePasoAlCostado;
  public Sprite poseImpactoAlcance;
}

// Clase jugable Alabardero (IDClase 7).
// Noble rico, presumido y competitivo: elige la fila, sostiene la posicion y alcanza enemigos detras del frente.
// Intrinsecas: Alcance de alabarda (AlabarderoComun.CalcularAlcance) y Arma pesada (moverse voluntariamente).
// Pasivas: Posicion Firme y Ataques en linea (se leen desde los componentes REPRESENTACION de la unidad).
// Poses propias: si un sprite no esta asignado se conserva la pose existente del prefab (arte PROVISORIO).
public class ClaseAlabardero : Unidad
{
  [Header("Poses Alabardero (asignar al llegar el arte definitivo)")]
  public Sprite Pose_Firme;          // idle/atento mientras dura Posicion Firme
  public Sprite Pose_ZonaControl;    // idle/atento mientras dura Zona de control (prioridad sobre Firme)
  public Sprite Pose_Fanfarronear;   // pose de habilidad de Fanfarronear (tambien la usa Coordinar)
  public Sprite Pose_GolpeDeAsta;    // pose de ataque de Golpe de Asta (golpe con el regaton/asta)
  public Sprite Pose_PasoAlCostado;  // pose durante el desplazamiento de Paso al Costado

  [SerializeReference] public List<AparienciaAlternativaUnidad> aparienciasAlternativas = new List<AparienciaAlternativaUnidad>();

  private AparienciaAlternativaAlabardero aparienciaAlternativaActiva;
  private UnidadPoseController poseControllerAlabardero;
  private Sprite poseIdleOriginal;
  private Sprite poseTurnoActivoOriginal;
  private bool poseEspecialActiva;

  // Estado de turno
  private bool turnoIniciado;
  private bool seMovioVoluntariamenteEsteTurno;
  private Buff buffFirmeActivo;
  private Buff buffArmaPesadaActivo;

  // Paso al Costado
  private readonly HashSet<Casilla> casillasOcupadasEsteTurno = new HashSet<Casilla>();
  private int pasosAlCostadoEsteTurno;
  private int evasionPasoAlCostadoAplicada;
  private bool pasoAlCostadoEnCurso;
  internal bool PasoEnCurso => pasoAlCostadoEnCurso;
  private float velocidadMovimientoAntesPaso;
  private Sprite poseMoverAntesPaso;
  private bool cooldownPasoPendienteFinTurno;

  // Zona de control
  private bool zonaControlActiva;
  private Buff buffZonaControlActivo;
  private readonly HashSet<Unidad> reaccionesZonaUsadas = new HashSet<Unidad>();
  private bool resolviendoReaccionZona;

  public bool ZonaControlActiva => zonaControlActiva;
  public bool PosicionFirmeActiva => buffFirmeActivo != null && !buffFirmeActivo.RemocionAplicada;
  public int PasosAlCostadoEsteTurno => pasosAlCostadoEsteTurno;
  public bool ResolviendoReaccionZona => resolviendoReaccionZona;

  public Sprite PoseFanfarronearActual => aparienciaAlternativaActiva?.poseFanfarronear ?? Pose_Fanfarronear;
  public Sprite PoseGolpeDeAstaActual => aparienciaAlternativaActiva?.poseGolpeDeAsta ?? Pose_GolpeDeAsta;
  public Sprite PoseImpactoAlcanceAlternativa => aparienciaAlternativaActiva?.poseImpactoAlcance;

  public override void AplicarAparienciaAlternativaAleatoria()
  {
    AplicarAparienciaAlternativaPorIndice(ElegirIndiceAparienciaAlternativaAleatoria());
  }

  public override void AplicarAparienciaAlternativaPorIndice(int indiceApariencia)
  {
    aparienciaAlternativaActiva = indiceApariencia >= 0 && EsIndiceAparienciaAlternativaValido(indiceApariencia)
      ? aparienciasAlternativas[indiceApariencia] as AparienciaAlternativaAlabardero
      : null;
    AplicarAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia);
    poseEspecialActiva = false;
    RefrescarPoseEspecial();
  }

  public override int ObtenerCantidadAparienciasAlternativas() =>
    ObtenerCantidadAparienciasAlternativasDesdeLista(aparienciasAlternativas);

  public override bool EsIndiceAparienciaAlternativaValido(int indiceApariencia) =>
    EsIndiceAparienciaAlternativaValidoDesdeLista(aparienciasAlternativas, indiceApariencia);

  public override Sprite ObtenerRetratoAparienciaAlternativa(int indiceApariencia) =>
    ObtenerRetratoAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia);

  public override List<int> ObtenerIndicesAparienciasAlternativasDisponibles() =>
    ObtenerIndicesAparienciasAlternativasDisponiblesDesdeLista(aparienciasAlternativas);

  public override int ElegirIndiceAparienciaAlternativaAleatoria() =>
    ElegirIndiceAparienciaAlternativaAleatoriaDesdeLista(aparienciasAlternativas);

  // ------------------------------------------------------------------ Ciclo de combate
  public override void ComienzoBatallaClase()
  {
    base.ComienzoBatallaClase();
    turnoIniciado = false;
    seMovioVoluntariamenteEsteTurno = false;
    LimpiarEstadosHastaInicioDeTurno();
  }

  public override void ActualizarClaseComienzoTurno()
  {
    base.ActualizarClaseComienzoTurno();
    LimpiarEstadosHastaInicioDeTurno();
    turnoIniciado = true;
    seMovioVoluntariamenteEsteTurno = false;
    pasosAlCostadoEsteTurno = 0;
    cooldownPasoPendienteFinTurno = false;
    casillasOcupadasEsteTurno.Clear();
    if (CasillaPosicion != null) { casillasOcupadasEsteTurno.Add(CasillaPosicion); }
  }

  // Llamado desde Unidad.TerminaTurnoEstaUnidad (hook agregado para esta clase).
  public override void AlTerminarTurnoClase(bool fueManualConBoton)
  {
    base.AlTerminarTurnoClase(fueManualConBoton);

    if (!turnoIniciado)
    {
      // El arranque del turno se aborto (p. ej. aturdido) o fue un turno retrasado: limpiar lo que dura
      // "hasta el inicio de su proximo turno" antes de aplicar lo nuevo.
      LimpiarEstadosHastaInicioDeTurno(conservarZona: zonaControlActiva);
    }

    // Paso al Costado: el enfriamiento empieza al terminar el turno.
    if (cooldownPasoPendienteFinTurno)
    {
      PasoAlCostado paso = GetComponent<PasoAlCostado>();
      paso?.IniciarEnfriamientoFinDeTurno();
      cooldownPasoPendienteFinTurno = false;
    }

    if (HP_actual > 0f && !seMovioVoluntariamenteEsteTurno)
    {
      ActivarPosicionFirme();
    }

    turnoIniciado = false;
  }

  void LimpiarEstadosHastaInicioDeTurno(bool conservarZona = false)
  {
    DesactivarPosicionFirme();

    if (buffArmaPesadaActivo != null && !buffArmaPesadaActivo.RemocionAplicada) { buffArmaPesadaActivo.RemoverBuff(this); }
    buffArmaPesadaActivo = null;
    AlabarderoComun.RemoverBuff(this, AlabarderoComun.BuffArmaPesada);

    if (!conservarZona) { CancelarZonaControl(false); }

    QuitarEvasionPasoAlCostado();
    AlabarderoComun.RemoverBuff(this, AlabarderoComun.BuffPasoAlCostado);
  }

  // ------------------------------------------------------------------ Posicion Firme
  int NivelPosicionFirme()
  {
    return AlabarderoComun.NivelPasiva<REPRESENTACIONPosicionFirme>(this);
  }

  void ActivarPosicionFirme()
  {
    int nivel = NivelPosicionFirme();
    if (nivel <= 0 || PosicionFirmeActiva) { return; }

    int defensa = nivel >= 3 ? 1 : 0;
    buffFirmeActivo = AlabarderoComun.AplicarBuff(this, AlabarderoComun.BuffPosicionFirme, true, -1, false, b =>
    {
      b.cantDefensa += defensa;
      b.suprimeTextoFlotante = false;
      b.buffDescr = AlabarderoComun.L(
        $"-{PorcentajeReduccionFirme(nivel)}% daño cuerpo a cuerpo recibido hasta el inicio de su turno.",
        $"-{PorcentajeReduccionFirme(nivel)}% melee damage taken until the start of their turn.",
        $"-{PorcentajeReduccionFirme(nivel)}% de dano corpo a corpo recebido até o início do seu turno.",
        $"直到其回合开始前，受到的近战伤害 -{PorcentajeReduccionFirme(nivel)}%。");
    }, this);

    AlabarderoVfx.PosicionFirme(this);

    if (nivel == 5)
    {
      SumarValentia(1, AlabarderoComun.L(uNombre + " planta los pies con soberbia", uNombre + " plants their feet with pride", uNombre + " finca os pés com soberba", uNombre + " 傲然站定"));
    }

    RefrescarPoseEspecial();
  }

  void DesactivarPosicionFirme()
  {
    if (buffFirmeActivo != null && !buffFirmeActivo.RemocionAplicada) { buffFirmeActivo.RemoverBuff(this); }
    buffFirmeActivo = null;
    AlabarderoComun.RemoverBuff(this, AlabarderoComun.BuffPosicionFirme);
    RefrescarPoseEspecial();
  }

  public static int PorcentajeReduccionFirme(int nivel)
  {
    switch (nivel)
    {
      case 1: return 20;
      case 2: return 25;
      case 3: return 25;
      case 4: return 35;
      case 5: return 25;
      default: return 0;
    }
  }

  public override void RecibirDanio(float danio, int tipoDanio, bool esCritico, Unidad uCausante, int delayEfectos = 0, bool ignoraArmadura = false)
  {
    // Contexto antes de cualquier await (igual que Unidad.RecibirDanio).
    if (PosicionFirmeActiva && uCausante != null && uCausante != this && danio > 0f)
    {
      ContextoHabilidadAtacante ctx = ModificadoresArmaduraUnidad.CapturarContexto(uCausante);
      if (ctx.valido && ctx.melee)
      {
        danio = danio * (100f - PorcentajeReduccionFirme(NivelPosicionFirme())) / 100f;
      }
    }

    base.RecibirDanio(danio, tipoDanio, esCritico, uCausante, delayEfectos, ignoraArmadura);
  }

  protected override void AlRecibirDanioReal(float danioReal, int tipoDanio, bool esCritico, Unidad uCausante)
  {
    base.AlRecibirDanioReal(danioReal, tipoDanio, esCritico, uCausante);
    if (danioReal > 0f && zonaControlActiva && NivelHabilidad<ZonaDeControl>() != 5)
    {
      CancelarZonaControl(true);
    }
  }

  // ------------------------------------------------------------------ Arma pesada (intrinseca)
  // Moverse voluntariamente: -2 Ataque y -1 Defensa hasta el inicio de su proximo turno (no se acumula).
  // Paso al Costado no la activa ni la quita, y tampoco impide Posicion Firme.
  public void NotificarMovimientoVoluntario()
  {
    seMovioVoluntariamenteEsteTurno = true;
    if (buffArmaPesadaActivo != null && !buffArmaPesadaActivo.RemocionAplicada) { return; }

    buffArmaPesadaActivo = AlabarderoComun.AplicarBuff(this, AlabarderoComun.BuffArmaPesada, false, -1, false, b =>
    {
      b.cantAtaque -= 2;
      b.cantDefensa -= 1;
      b.buffDescr = AlabarderoComun.L(
        "Hasta el inicio de su próximo turno.",
        "Until the start of their next turn.",
        "Até o início do seu próximo turno.",
        "持续到其下回合开始。");
    }, this);
  }

  // Bloqueo de movimiento normal despues de usar Paso al Costado (Casilla.OnMouseDown lo consulta).
  // Arma pesada se detecta en ChequearSeMovio, asi cubre tambien el intercambio con un aliado.
  public bool PuedeMoverseNormalmente()
  {
    return pasosAlCostadoEsteTurno <= 0 && !pasoAlCostadoEnCurso;
  }

  // Zona de control activa: los aliados no pueden intercambiar con el (Casilla.OnMouseDown y su vista previa).
  public bool BloqueaIntercambioPorZona => zonaControlActiva;

  public void InformarIntercambioBloqueadoPorZona()
  {
    string texto = AlabarderoComun.L(
      "No se puede intercambiar con él mientras mantiene la Zona de control.",
      "Cannot swap with him while he holds the Zone of Control.",
      "Não é possível trocar com ele enquanto mantém a Zona de controle.",
      "其维持控制区域时无法与其互换位置。");
    _ = GenerarTextoFlotante(AlabarderoComun.L("Zona de control", "Zone of Control", "Zona de controle", "控制区域"), Color.gray, FloatingTextContext.Resist);
    BattleManager.Instance?.EscribirLog(texto);
  }

  public void InformarMovimientoBloqueadoPorPaso()
  {
    string texto = AlabarderoComun.L(
      "Tras Paso al Costado no puede moverse normalmente este turno.",
      "After Side Step they cannot move normally this turn.",
      "Após Passo ao Lado não pode se mover normalmente neste turno.",
      "使用侧步后，本回合不能正常移动。");
    _ = GenerarTextoFlotante(texto, Color.gray, FloatingTextContext.Resist);
    BattleManager.Instance?.EscribirLog(texto);
  }

  // ------------------------------------------------------------------ Paso al Costado
  public bool CasillaOcupadaEsteTurno(Casilla casilla)
  {
    return casilla != null && casillasOcupadasEsteTurno.Contains(casilla);
  }

  public void IniciarPasoAlCostado(float factorVelocidad)
  {
    pasoAlCostadoEnCurso = true;
    velocidadMovimientoAntesPaso = velocidadMovimiento;
    velocidadMovimiento = velocidadMovimiento * factorVelocidad;

    if (poseControllerAlabardero == null) { poseControllerAlabardero = GetComponent<UnidadPoseController>(); }
    if (poseControllerAlabardero != null)
    {
      poseMoverAntesPaso = poseControllerAlabardero.poseMover;
      Sprite poseActiva = aparienciaAlternativaActiva?.posePasoAlCostado ?? Pose_PasoAlCostado ?? poseControllerAlabardero.poseTurnoActivo;
      if (poseActiva != null) { poseControllerAlabardero.poseMover = poseActiva; }
    }
  }

  public void CancelarPasoAlCostado()
  {
    if (!pasoAlCostadoEnCurso) { return; }
    RestaurarMovimientoPaso();
  }

  void RestaurarMovimientoPaso()
  {
    pasoAlCostadoEnCurso = false;
    if (velocidadMovimientoAntesPaso > 0f) { velocidadMovimiento = velocidadMovimientoAntesPaso; }
    if (poseControllerAlabardero != null && poseMoverAntesPaso != null)
    {
      poseControllerAlabardero.poseMover = poseMoverAntesPaso;
    }
    poseMoverAntesPaso = null;
  }

  public override void ChequearSeMovio()
  {
    // Voluntario = se movio en su propio turno por eleccion propia (no forzado, no intercambiado, no Paso al Costado).
    bool movimientoVoluntario = !pasoAlCostadoEnCurso && !MovimientoForzadoEnCurso
      && BattleManager.Instance != null && BattleManager.Instance.unidadActiva == this;

    base.ChequearSeMovio();

    if (movimientoVoluntario)
    {
      NotificarMovimientoVoluntario();
    }

    if (BattleManager.Instance != null && BattleManager.Instance.unidadActiva == this && CasillaPosicion != null)
    {
      casillasOcupadasEsteTurno.Add(CasillaPosicion);
    }

    if (pasoAlCostadoEnCurso)
    {
      RestaurarMovimientoPaso();
      CompletarPasoAlCostado();
    }
  }

  void CompletarPasoAlCostado()
  {
    pasosAlCostadoEsteTurno++;
    cooldownPasoPendienteFinTurno = true;
    // Paso al Costado no cuenta como moverse para Posicion Firme (pedido de Pablo, 2026-12-06).

    estado_evasion++;
    evasionPasoAlCostadoAplicada++;

    PasoAlCostado paso = GetComponent<PasoAlCostado>();
    if (paso != null && paso.NIVEL == 4)
    {
      AlabarderoComun.AplicarBuff(this, AlabarderoComun.BuffPasoAlCostado, true, -1, true, b =>
      {
        b.cantAtaque += 1;
        b.buffDescr = AlabarderoComun.L("Hasta el inicio de su próximo turno.", "Until the start of their next turn.", "Até o início do seu próximo turno.", "持续到其下回合开始。");
      }, this, true);
    }

    paso?.AlCompletarPaso();
    AlabarderoVfx.PasoFin(this);
    BattleManager.Instance?.scUIInfoChar?.RefrescarSegunEstadoActual();
  }

  void QuitarEvasionPasoAlCostado()
  {
    if (evasionPasoAlCostadoAplicada > 0)
    {
      // La Evasion se pierde al recibir daño: solo se quitan las cargas que sigan en pie.
      estado_evasion -= Mathf.Min(evasionPasoAlCostadoAplicada, Mathf.Max(0, estado_evasion));
    }
    evasionPasoAlCostadoAplicada = 0;
  }

  // ------------------------------------------------------------------ Zona de control
  public void ActivarZonaControl()
  {
    zonaControlActiva = true;
    reaccionesZonaUsadas.Clear();
    if (buffZonaControlActivo == null || buffZonaControlActivo.RemocionAplicada)
    {
      buffZonaControlActivo = AlabarderoComun.AplicarBuff(this, AlabarderoComun.BuffZonaControl, true, -1, false, b =>
      {
        b.cantDefensa -= 1;
        b.buffDescr = AlabarderoComun.L(
          "Controla casillas enemigas con su alabarda.",
          "Controls enemy cells with the halberd.",
          "Controla casas inimigas com a alabarda.",
          "以长戟控制敌方格子。");
      }, this);
    }
    RefrescarPoseEspecial();
  }

  public bool PuedeReaccionarZonaContra(Unidad enemigo)
  {
    return zonaControlActiva && enemigo != null && !reaccionesZonaUsadas.Contains(enemigo) && HP_actual > 0f && !resolviendoReaccionZona;
  }

  public void RegistrarReaccionZona(Unidad enemigo, bool iniciando)
  {
    if (iniciando)
    {
      if (enemigo != null) { reaccionesZonaUsadas.Add(enemigo); }
      resolviendoReaccionZona = true;
    }
    else
    {
      resolviendoReaccionZona = false;
    }
  }

  // Cancela la zona: quita marcas, pose y el -1 Defensa.
  public void CancelarZonaControl(bool mostrarTexto)
  {
    bool estabaActiva = zonaControlActiva;
    zonaControlActiva = false;
    reaccionesZonaUsadas.Clear();

    if (buffZonaControlActivo != null && !buffZonaControlActivo.RemocionAplicada) { buffZonaControlActivo.RemoverBuff(this); }
    buffZonaControlActivo = null;
    AlabarderoComun.RemoverBuff(this, AlabarderoComun.BuffZonaControl);

    TrampaZonaControl.DestruirTrampasDe(this);
    RefrescarPoseEspecial();

    if (estabaActiva && mostrarTexto && HP_actual > 0f)
    {
      _ = GenerarTextoFlotante("<s>" + AlabarderoComun.L("Zona de control", "Zone of Control", "Zona de controle", "控制区域") + "</s>", Color.gray, FloatingTextContext.Resist);
      AlabarderoVfx.ZonaCancelada(this);
    }
  }

  // ------------------------------------------------------------------ Poses
  void RefrescarPoseEspecial()
  {
    if (poseControllerAlabardero == null) { poseControllerAlabardero = GetComponent<UnidadPoseController>(); }
    if (poseControllerAlabardero == null) { return; }

    Sprite poseZona = aparienciaAlternativaActiva?.poseZonaControl ?? Pose_ZonaControl;
    Sprite poseFirme = aparienciaAlternativaActiva?.poseFirme ?? Pose_Firme;
    Sprite poseEspecial = null;
    if (zonaControlActiva && poseZona != null) { poseEspecial = poseZona; }
    else if (PosicionFirmeActiva && poseFirme != null) { poseEspecial = poseFirme; }

    if (poseEspecial != null)
    {
      if (!poseEspecialActiva)
      {
        poseIdleOriginal = poseControllerAlabardero.poseIdle;
        poseTurnoActivoOriginal = poseControllerAlabardero.poseTurnoActivo;
      }
      poseControllerAlabardero.poseIdle = poseEspecial;
      poseControllerAlabardero.poseTurnoActivo = poseEspecial;
      poseEspecialActiva = true;
      poseControllerAlabardero.SetIdle();
      return;
    }

    if (poseEspecialActiva)
    {
      poseControllerAlabardero.poseIdle = poseIdleOriginal;
      poseControllerAlabardero.poseTurnoActivo = poseTurnoActivoOriginal;
      poseControllerAlabardero.RefrescarPoseActual();
    }
    poseEspecialActiva = false;
  }

  // Cambia temporalmente la pose de ataque o de habilidad para una habilidad concreta. Devuelve el sprite anterior.
  public Sprite AplicarPoseTemporal(bool esAtaque, Sprite pose)
  {
    if (pose == null) { return null; }
    if (poseControllerAlabardero == null) { poseControllerAlabardero = GetComponent<UnidadPoseController>(); }
    if (poseControllerAlabardero == null) { return null; }

    Sprite anterior = esAtaque ? poseControllerAlabardero.poseAtacar : poseControllerAlabardero.poseHabilidad;
    if (esAtaque) { poseControllerAlabardero.poseAtacar = pose; }
    else { poseControllerAlabardero.poseHabilidad = pose; }
    return anterior;
  }

  public void RestaurarPoseTemporal(bool esAtaque, Sprite anterior)
  {
    if (anterior == null || poseControllerAlabardero == null) { return; }
    if (esAtaque) { poseControllerAlabardero.poseAtacar = anterior; }
    else { poseControllerAlabardero.poseHabilidad = anterior; }
  }

  int NivelHabilidad<T>() where T : Habilidad
  {
    return AlabarderoComun.NivelPasiva<T>(this);
  }
}
