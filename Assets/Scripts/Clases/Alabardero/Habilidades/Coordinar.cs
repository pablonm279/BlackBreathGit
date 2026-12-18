using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Activa 7 (IDenClase 9): Coordinar. Elige un aliado que todavia no actuo esta ronda: el turno del Alabardero
// termina y el aliado actua inmediatamente. En la ronda siguiente vuelve a su lugar habitual (orden por iniciativa).
// Durante el turno adelantado: +1 AP y +1 Ataque. Luego queda con -1 Defensa hasta el inicio de su siguiente turno.
// Ceder iniciativa: si al Alabardero le queda al menos 1 AP tras pagar, el aliado gana +1 AP extra.
public class Coordinar : Habilidad
{
  public override void Awake()
  {
    nombre = "Coordinar";
    IDenClase = 9;
    costoAP = 1;
    costoPM = 0;
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    esforzable = 0;
    esCargable = false;
    esMelee = false;
    esHostil = false;
    bAfectaObstaculos = false;
    ActualizarParametrosPorNivel();
    imHab = AlabarderoComun.CargarIcono("Alabardero_Coordinar");
    ActualizarDescripcion();
  }

  void ActualizarParametrosPorNivel()
  {
    cooldownMax = NIVEL >= 3 ? 3 : 4;
  }

  int BonusAtaque => NIVEL >= 2 ? 2 : 1;
  int BonusAP => NIVEL == 5 ? 2 : 1;
  bool AplicaDescolocado => NIVEL != 4;

  Unidad aliadoElegido;

  public static bool PuedeSerCoordinado(Unidad usuario, Unidad aliado)
  {
    BattleManager bm = BattleManager.Instance;
    if (bm == null || usuario == null || aliado == null || aliado == usuario || aliado.HP_actual <= 0f) { return false; }
    if (aliado.CasillaPosicion == null || usuario.CasillaPosicion == null || aliado.CasillaPosicion.lado != usuario.CasillaPosicion.lado) { return false; }
    int indice = bm.lUnidadesTotal.IndexOf(aliado);
    return indice >= 0 && indice >= bm.indexTurno; // todavia no actuo esta ronda
  }

  public override void Activar()
  {
    ActualizarParametrosPorNivel();
    Casilla origen = scEstaUnidad.CasillaPosicion;
    lCasillasafectadas = new List<Casilla>();
    List<Unidad> aliados = new List<Unidad>();
    if (origen != null && origen.ladoGO != null)
    {
      foreach (Transform child in origen.ladoGO.transform)
      {
        Casilla c = child.GetComponent<Casilla>();
        Unidad u = c != null && c.Presente != null ? c.Presente.GetComponent<Unidad>() : null;
        if (u != null && PuedeSerCoordinado(scEstaUnidad, u) && !aliados.Contains(u))
        {
          aliados.Add(u);
          c.ActivarCapaColorAzul();
        }
      }
    }

    if (aliados.Count == 0)
    {
      _ = scEstaUnidad.GenerarTextoFlotante(AlabarderoComun.L("Ningún aliado pendiente de actuar", "No ally left to act", "Nenhum aliado pendente", "没有尚未行动的友军"), Color.gray, FloatingTextContext.Resist);
    }

    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = aliados;
    BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.SeleccionandoObjetivo = true;
    BattleManager.Instance.HabilidadActiva = this;
  }

  protected override async Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
  {
    ActualizarParametrosPorNivel();
    aliadoElegido = null;
    if (Objetivos != null)
    {
      foreach (object o in Objetivos)
      {
        if (o is Unidad u && PuedeSerCoordinado(scEstaUnidad, u)) { aliadoElegido = u; break; }
      }
    }
    if (aliadoElegido == null) { return; }
    Unidad aliado = aliadoElegido;

    ClaseAlabardero alabardero = scEstaUnidad as ClaseAlabardero;
    Sprite poseAnterior = alabardero != null ? alabardero.AplicarPoseTemporal(false, alabardero.PoseFanfarronearActual) : null;
    try
    {
      await base.ResolverInterno(new List<object> { aliado }, casillaOrigenTrampas);
    }
    finally
    {
      alabardero?.RestaurarPoseTemporal(false, poseAnterior);
    }

    BattleManager bm = BattleManager.Instance;
    if (bm == null || scEstaUnidad.TurnoInterrumpidoPorDerribo || bm.unidadActiva != scEstaUnidad || !PuedeSerCoordinado(scEstaUnidad, aliado))
    {
      return;
    }

    bool cedeIniciativa = scEstaUnidad.ObtenerAPActual() >= 1f;
    int apExtra = BonusAP + (cedeIniciativa ? 1 : 0);
    int bonusAtaque = BonusAtaque;

    // Bonos para el turno adelantado (se consumen en su ArrancaTurno / al terminar ese turno).
    aliado.estado_APModificador += apExtra;
    AlabarderoComun.AplicarBuff(aliado, AlabarderoComun.BuffCoordinado, true, 1, false, b =>
    {
      b.cantAtaque += bonusAtaque;
      // Fila de AP: el bono real va por estado_APModificador, no por el buff.
      b.buffDescr = AlabarderoComun.L("PA: ", "AP: ", "PA: ", "行动点：") + "<color=green>" + apExtra + "</color>";
    }, scEstaUnidad);

    if (AplicaDescolocado)
    {
      // Dura el turno adelantado y expira al INICIO de su turno siguiente (Buff.CustomEffectInicioTurnoID 2).
      AlabarderoComun.AplicarBuff(aliado, AlabarderoComun.BuffDescolocado, false, 3, false, b =>
      {
        b.cantDefensa -= 1;
        b.CustomEffectInicioTurnoID = 2;
        b.buffDescr = AlabarderoComun.L("Hasta el inicio de su próximo turno.", "Until the start of their next turn.", "Até o início do seu próximo turno.", "持续到其下回合开始。");
      }, scEstaUnidad);
    }

    AlabarderoVfx.Coordinar(scEstaUnidad, aliado);

    string nombreAlab = TRADU.i != null ? TRADU.i.Traducir(scEstaUnidad.uNombre) : scEstaUnidad.uNombre;
    string nombreAliado = TRADU.i != null ? TRADU.i.Traducir(aliado.uNombre) : aliado.uNombre;
    bm.EscribirLog(AlabarderoComun.L(
      $"{nombreAlab} coordina a {nombreAliado}: actúa ahora (+{apExtra} AP" + (cedeIniciativa ? ", cede la iniciativa" : "") + ").",
      $"{nombreAlab} coordinates {nombreAliado}: they act now (+{apExtra} AP" + (cedeIniciativa ? ", initiative ceded" : "") + ").",
      $"{nombreAlab} coordena {nombreAliado}: age agora (+{apExtra} AP" + (cedeIniciativa ? ", cede a iniciativa" : "") + ").",
      $"{nombreAlab} 协调 {nombreAliado}：立即行动（+{apExtra} AP" + (cedeIniciativa ? "，让出先手" : "") + "）。"));

    // Mueve al aliado al proximo lugar de la cola y termina el turno del Alabardero (patron de RetrasarTurno).
    bm.RemoverUnidadDeOrdenTurno(aliado);
    int indiceInsercion = Mathf.Clamp(bm.indexTurno, 0, bm.lUnidadesTotal.Count);
    bm.lUnidadesTotal.Insert(indiceInsercion, aliado);
    bm.scUIBarraOrdenTurno.ActualizarBarraOrdenTurno();
    bm.TerminarTurno();
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaObjetivo)
  {
    // Los efectos se aplican en Resolver, despues de pagar el AP (Ceder iniciativa depende del AP restante).
  }

  public override void ActualizarDescripcion()
  {
    ActualizarParametrosPorNivel();
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, AlabarderoComun.L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
    string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");

    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Objetivo, AlabarderoComun.L("Un aliado que todavía no actuó esta ronda.", "An ally who has not acted this round.", "Um aliado que ainda não agiu nesta rodada.", "本轮尚未行动的一名友军。")),
      FilaGrilla(EtiquetaGrilla.Efecto, AlabarderoComun.L(
        "Termina su turno y el aliado actúa de inmediato.",
        "Ends their turn and the ally acts immediately.",
        "Termina o turno e o aliado age imediatamente.",
        "结束自己的回合，友军立即行动。")),
      FilaGrilla(EtiquetaGrilla.Bonificacion, AlabarderoComun.L($"El aliado: +{BonusAP} {ap}, +{BonusAtaque} {ataque}.", $"The ally: +{BonusAP} {ap}, +{BonusAtaque} {ataque}.", $"O aliado: +{BonusAP} {ap}, +{BonusAtaque} {ataque}.", $"友军：{ap} +{BonusAP}，{ataque} +{BonusAtaque}。")),
      FilaGrilla(EtiquetaGrilla.Activacion, AlabarderoComun.L($"Si le sobra {ap}, el aliado gana +1 {ap} más.", $"If they have {ap} left, the ally gains +1 more {ap}.", $"Se sobrar {ap}, o aliado ganha +1 {ap} a mais.", $"若仍有剩余{ap}，友军再 +1 {ap}。"))
    };
    if (AplicaDescolocado)
    {
      filas.Add(FilaGrilla(EtiquetaGrilla.Limite, AlabarderoComun.L($"El aliado: -1 {defensa} hasta su próximo turno.", $"The ally: -1 {defensa} until their next turn.", $"O aliado: -1 {defensa} até o próximo turno.", $"友军：{defensa} -1，直到其下回合。")));
    }

    string t = AlabarderoComun.L("Coordinar", "Coordinate", "Coordenar", "协调");
    string titulo = NIVEL == 2 ? t + " II" : NIVEL == 3 ? t + " III" : NIVEL == 4 ? t + " IV a" : NIVEL == 5 ? t + " IV b" : t + " I";
    string mejora = null;
    if (DebeMostrarProximaMejoraDescripcion())
    {
      if (NIVEL == 1) { mejora = AlabarderoComun.L("II: +2 Ataque en total.", "II: +2 Attack total.", "II: +2 Ataque no total.", "II：攻击共 +2。"); }
      else if (NIVEL == 2) { mejora = AlabarderoComun.L("III: enfriamiento 3.", "III: cooldown 3.", "III: recarga 3.", "III：冷却 3。"); }
      else if (NIVEL == 3) { mejora = AlabarderoComun.L("IV a: sin -1 Defensa.\nIV b: +2 AP (+3 al ceder iniciativa).", "IV a: no -1 Defense.\nIV b: +2 AP (+3 when ceding initiative).", "IV a: sem -1 Defesa.\nIV b: +2 AP (+3 ao ceder a iniciativa).", "IV a：不再防御 -1。\nIV b：+2 AP（让出先手时 +3）。"); }
    }

    txtDescripcion = ConstruirDescripcionGrilla(
      titulo,
      AlabarderoComun.L("Señala con la alabarda: «Tú primero. Yo ya lo tengo resuelto».", "Points the halberd: \"You first. I have it handled.\"", "Aponta a alabarda: «Você primeiro. Eu já resolvi».", "长戟一指：“你先上，我早有安排。”"),
      filas,
      proximaMejora: mejora);
  }
}
