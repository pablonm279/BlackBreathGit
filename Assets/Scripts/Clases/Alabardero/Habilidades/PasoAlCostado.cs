using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Activa 5 (IDenClase 7): Paso al Costado. Paso lateral a la casilla adyacente de la misma columna propia.
// 1 AP por uso; varios usos por turno intercalables con ataques. Puede intercambiar con un aliado (reglas normales).
// Cada paso completado da 1 Evasion hasta el inicio de su proximo turno. No activa Arma pesada.
// No puede volver a una casilla ocupada este turno (incluida la inicial). Tras el primer uso no puede moverse
// normalmente. El enfriamiento empieza al terminar el turno.
public class PasoAlCostado : Habilidad
{
  const float FactorVelocidadPaso = 0.55f; // desplazamiento mas lento que el movimiento normal

  public override void Awake()
  {
    nombre = "Paso al Costado";
    IDenClase = 7;
    costoAP = 1;
    costoPM = 0;
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    poneTrampas = true; // seleccion de casilla (Casilla.OnMouseDown -> Resolver(null, casilla))
    esforzable = 0;
    esCargable = false;
    esMelee = false;
    esHostil = false;
    bAfectaObstaculos = false;
    omitirAnimacionDeUso = true; // la pose la da el propio desplazamiento
    omitirFocoCamara = true;
    esDiscreta = true;
    cooldownMax = CooldownNivel();
    imHab = AlabarderoComun.CargarIcono("Alabardero_PasoAlCostado");
    ActualizarDescripcion();
  }

  public int UsosPorTurno
  {
    get
    {
      if (NIVEL <= 1) { return 2; }
      if (NIVEL == 2) { return 3; }
      return 4; // III, IV a y IV b
    }
  }

  int CooldownNivel() { return NIVEL == 5 ? 2 : 3; }

  ClaseAlabardero Alabardero => scEstaUnidad as ClaseAlabardero;

  // Preview: casilla de destino del paso.
  protected override List<Casilla> ObtenerCasillasPreviewIcono(Casilla objetivo)
  {
    return lCasillasafectadas.Contains(objetivo) ? new List<Casilla> { objetivo } : null;
  }

  public override void Activar()
  {
    cooldownMax = CooldownNivel();
    ClaseAlabardero alabardero = Alabardero;
    if (alabardero == null || alabardero.CasillaPosicion == null) { return; }

    if (alabardero.PasosAlCostadoEsteTurno >= UsosPorTurno)
    {
      _ = alabardero.GenerarTextoFlotante(AlabarderoComun.L("Sin pasos disponibles", "No steps left", "Sem passos disponíveis", "没有可用的侧步"), Color.gray, FloatingTextContext.Resist);
      return;
    }
    if (alabardero.movimientoEnCurso)
    {
      return;
    }

    lCasillasafectadas = ObtenerDestinosValidos(alabardero);
    List<Unidad> aliados = new List<Unidad>();
    foreach (Casilla c in lCasillasafectadas)
    {
      c.ActivarCapaColorAzul();
      Unidad u = c.Presente != null ? c.Presente.GetComponent<Unidad>() : null;
      if (u != null && !aliados.Contains(u)) { aliados.Add(u); }
    }

    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = aliados;
    BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.SeleccionandoObjetivo = true;
    BattleManager.Instance.HabilidadActiva = this;
  }

  List<Casilla> ObtenerDestinosValidos(ClaseAlabardero alabardero)
  {
    List<Casilla> destinos = new List<Casilla>();
    Casilla origen = alabardero.CasillaPosicion;
    if (origen == null || origen.ladoGO == null || alabardero.estado_inmovil > 0 || alabardero.bGrande) { return destinos; }

    LadoManager lado = origen.ladoGO.GetComponent<LadoManager>();
    if (lado == null) { return destinos; }

    for (int dy = -1; dy <= 1; dy += 2)
    {
      Casilla c = lado.ObtenerCasillaPorIndex(origen.posX, origen.posY + dy);
      if (EsDestinoValido(alabardero, c)) { destinos.Add(c); }
    }
    return destinos;
  }

  bool EsDestinoValido(ClaseAlabardero alabardero, Casilla destino)
  {
    if (destino == null || alabardero.CasillaOcupadaEsteTurno(destino)) { return false; }
    if (destino.Presente == null) { return alabardero.PuedeOcuparCasilla(destino); }

    Unidad aliado = destino.Presente.GetComponent<Unidad>();
    if (aliado == null || aliado == alabardero || aliado.bGrande) { return false; }
    if (aliado.CasillaPosicion == null || aliado.CasillaPosicion.lado != alabardero.CasillaPosicion.lado) { return false; }
    return true; // el resto de las reglas de intercambio se validan al confirmar, con su mensaje
  }

  protected override async Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
  {
    ClaseAlabardero alabardero = Alabardero;
    Casilla destino = casillaOrigenTrampas;
    if (destino == null && Objetivos != null)
    {
      foreach (object o in Objetivos)
      {
        if (o is Unidad u && u.CasillaPosicion != null) { destino = u.CasillaPosicion; break; }
      }
    }

    if (alabardero == null || destino == null || !EsDestinoValido(alabardero, destino) || !ValidarReglasIntercambio(alabardero, destino))
    {
      CancelarSeleccion();
      return;
    }

    // El enfriamiento no corre al usarla: empieza al terminar el turno (o al agotar los usos).
    int cooldownReal = CooldownNivel();
    cooldownMax = 0;
    try
    {
      await base.ResolverInterno(null, destino);
    }
    finally
    {
      cooldownMax = cooldownReal;
    }
  }

  bool ValidarReglasIntercambio(ClaseAlabardero alabardero, Casilla destino)
  {
    Unidad aliado = destino.Presente != null ? destino.Presente.GetComponent<Unidad>() : null;
    if (aliado == null) { return true; }

    if (aliado.estado_inmovil > 0)
    {
      BattleManager.Instance.EscribirLog(TRADU.i.Traducir("No puedes intercambiar con una unidad inmovilizada."));
      return false;
    }
    if (aliado.TieneBuffNombre("Desplazado"))
    {
      BattleManager.Instance.EscribirLog(TRADU.i.Traducir("No puedes intercambiar con una unidad que ya está Desplazada."));
      return false;
    }
    AdministradorEscenas admin = CampaignManager.Instance != null ? CampaignManager.Instance.scAdministradorEscenas : null;
    if (admin != null && admin.DebeBloquearIntercambioPorIndividualista(alabardero, aliado, out Unidad unidadTextoBloqueo))
    {
      admin.MostrarTextoIntercambioBloqueadoIndividualista(unidadTextoBloqueo);
      return false;
    }
    return true;
  }

  void CancelarSeleccion()
  {
    BattleManager bm = BattleManager.Instance;
    if (bm == null) { return; }
    bm.SeleccionandoObjetivo = false;
    bm.HabilidadActiva = null;
    bm.LimpiarCapasCasillas();
    bm.scUIBotonesHab?.DeseleccionarTodas();
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaObjetivo)
  {
    ClaseAlabardero alabardero = Alabardero;
    Casilla destino = casillaObjetivo;
    if (alabardero == null || destino == null || alabardero.CasillaPosicion == null) { return; }

    Casilla origen = alabardero.CasillaPosicion;
    Unidad aliado = destino.Presente != null ? destino.Presente.GetComponent<Unidad>() : null;

    AlabarderoVfx.PasoInicio(alabardero);
    alabardero.IniciarPasoAlCostado(FactorVelocidadPaso);

    if (aliado != null && aliado != alabardero)
    {
      // Intercambio con aliado: mismo patron que Casilla.OnMouseDown (incluye Desplazado).
      aliado.CasillaForzadoaMover = origen;

      Buff desplazado = new Buff();
      desplazado.buffNombre = "Desplazado";
      desplazado.buffDescr = string.Empty; // las filas ya muestran PA Máximo -1 y la duración
      desplazado.boolfDebufftBuff = false;
      desplazado.cantAPMax = -1;
      desplazado.DuracionBuffRondas = 1;
      desplazado.AplicarBuff(aliado);
      ComponentCopier.CopyComponent(desplazado, aliado.gameObject);

      alabardero.LiberarCasillasOcupadas(true);
      aliado.LiberarCasillasOcupadas(true);
    }

    alabardero.CasillaDeseadaMov = destino;
  }

  // Llamado por ClaseAlabardero al completar cada paso.
  public void AlCompletarPaso()
  {
    ClaseAlabardero alabardero = Alabardero;
    if (alabardero != null && alabardero.PasosAlCostadoEsteTurno >= UsosPorTurno)
    {
      cooldownActual = CooldownNivel(); // usos agotados: se ve en enfriamiento
    }
  }

  // Llamado por ClaseAlabardero al terminar el turno si se uso al menos una vez.
  public void IniciarEnfriamientoFinDeTurno()
  {
    cooldownMax = CooldownNivel();
    cooldownActual = cooldownMax;
  }

  public override void ActualizarDescripcion()
  {
    string evasion = TerminoDescripcion(TerminoDescripcionId.Evasion, AlabarderoComun.L("Evasión", "Evasion", "Evasão", "闪避"));
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string apIcono = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");
    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Trayecto, AlabarderoComun.L(
        "1 casilla hacia un costado. Puede intercambiar con un aliado.",
        "1 cell to the side. Can swap with an ally.",
        "1 casa para o lado. Pode trocar com um aliado.",
        "向侧面移动一格。可与友军互换。")),
      FilaGrilla(EtiquetaGrilla.Uso, AlabarderoComun.L($"Hasta {UsosPorTurno} por turno.", $"Up to {UsosPorTurno} per turn.", $"Até {UsosPorTurno} por turno.", $"每回合至多 {UsosPorTurno} 次。")),
      FilaGrilla(EtiquetaGrilla.Bonificacion, NIVEL == 4
        ? AlabarderoComun.L($"+1 {evasion} y +1 {ataque} por paso, hasta su próximo turno.", $"+1 {evasion} and +1 {ataque} per step, until their next turn.", $"+1 {evasion} e +1 {ataque} por passo, até o próximo turno.", $"每步 {evasion} +1、{ataque} +1，直到其下回合。")
        : AlabarderoComun.L($"+1 {evasion} por paso, hasta su próximo turno.", $"+1 {evasion} per step, until their next turn.", $"+1 {evasion} por passo, até o próximo turno.", $"每步 {evasion} +1，直到其下回合。")),
      FilaGrilla(EtiquetaGrilla.Limite, AlabarderoComun.L(
        "No puede volver a una casilla ya ocupada este turno ni moverse normalmente.",
        "Cannot return to a cell already occupied this turn or move normally.",
        "Não pode voltar a uma casa já ocupada neste turno nem se mover normalmente.",
        "不能回到本回合占据过的格子，也不能正常移动。"))
    };

    string t = AlabarderoComun.L("Paso al Costado", "Side Step", "Passo ao Lado", "侧步");
    string titulo = NIVEL == 2 ? t + " II" : NIVEL == 3 ? t + " III" : NIVEL == 4 ? t + " IV a" : NIVEL == 5 ? t + " IV b" : t + " I";
    string mejora = null;
    if (DebeMostrarProximaMejoraDescripcion())
    {
      if (NIVEL == 1) { mejora = AlabarderoComun.L("II: 3 usos.", "II: 3 uses.", "II: 3 usos.", "II：3 次。"); }
      else if (NIVEL == 2) { mejora = AlabarderoComun.L("III: 4 usos.", "III: 4 uses.", "III: 4 usos.", "III：4 次。"); }
      else if (NIVEL == 3) { mejora = AlabarderoComun.L("IV a: +1 Ataque acumulable por paso.\nIV b: enfriamiento 2.", "IV a: +1 stacking Attack per step.\nIV b: cooldown 2.", "IV a: +1 Ataque acumulável por passo.\nIV b: recarga 2.", "IV a：每步攻击 +1（可叠加）。\nIV b：冷却 2。"); }
    }

    txtDescripcion = ConstruirDescripcionGrilla(
      titulo,
      AlabarderoComun.L("Un paso de esgrima de salón, ejecutado con desdén.", "A ballroom fencing step, performed with disdain.", "Um passo de esgrima de salão, executado com desdém.", "以轻蔑姿态踏出的一记沙龙剑步。"),
      filas,
      costoSuperior: $"{costoAP} <space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>  {CooldownNivel()} <space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>",
      proximaMejora: mejora);
  }
}
