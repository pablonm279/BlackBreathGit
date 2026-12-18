using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Activa 2 (IDenClase 4): Zona de control. Solo desde la primera columna propia.
// Marca las 3 casillas enemigas del frente (fila propia y adyacentes) y las 2 casillas detras de la central.
// Dura hasta el inicio de su proximo turno. -1 Defensa mientras este activa.
// Un enemigo que entra a una casilla marcada durante su propio turno recibe un ataque basico de oportunidad
// (-1 Ataque, -20% daño; sin Ataques en linea), una sola vez por enemigo y activacion. Si impacta, el enemigo
// termina su turno. Si falla, o si el Alabardero recibe daño, la zona se cancela (salvo IV a / IV b).
// Referencia tecnica: Vigilancia del Explorador (trampas por casilla con creador).
public class ZonaDeControl : Habilidad
{
  public override void Awake()
  {
    nombre = "Zona de control";
    IDenClase = 4;
    costoAP = 3;
    costoPM = 0;
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    poneTrampas = true;
    esforzable = 0;
    esCargable = false;
    esMelee = false;
    esHostil = true;
    cooldownMax = 3;
    bAfectaObstaculos = false;
    omitirFocoCamara = true;
    imHab = AlabarderoComun.CargarIcono("Alabardero_ZonaDeControl");
    ActualizarDescripcion();
  }

  public int PenalizadorAtaqueReaccion => NIVEL >= 3 ? 0 : 1;
  public int PenalizadorDanioReaccion => NIVEL >= 2 ? 15 : 20;
  public bool PersisteAlFallar => NIVEL == 4;
  public bool PersisteAlRecibirDanio => NIVEL == 5;

  public static List<Casilla> ObtenerCasillasZona(Unidad usuario)
  {
    List<Casilla> casillas = new List<Casilla>();
    Casilla origen = usuario != null ? usuario.CasillaPosicion : null;
    if (origen == null || origen.posX != 3 || origen.ladoOpuesto == null) { return casillas; }

    LadoManager ladoEnemigo = origen.ladoOpuesto.GetComponent<LadoManager>();
    if (ladoEnemigo == null) { return casillas; }

    for (int dy = -1; dy <= 1; dy++)
    {
      Casilla c = ladoEnemigo.ObtenerCasillaPorIndex(3, origen.posY + dy);
      if (c != null) { casillas.Add(c); }
    }
    // Y la casilla central de la columna del medio (la de atras del todo no entra).
    Casilla medio = ladoEnemigo.ObtenerCasillaPorIndex(2, origen.posY);
    if (medio != null) { casillas.Add(medio); }
    return casillas;
  }

  public override void Activar()
  {
    lCasillasafectadas = ObtenerCasillasZona(scEstaUnidad);
    if (lCasillasafectadas.Count == 0)
    {
      _ = scEstaUnidad.GenerarTextoFlotante(AlabarderoComun.L("Solo desde la primera columna", "Only from the front column", "Só da primeira coluna", "仅限第一列使用"), Color.gray, FloatingTextContext.Resist);
      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
      return;
    }

    // Como Vigilancia: se elige una casilla de la zona, no un enemigo.
    foreach (Casilla c in lCasillasafectadas)
    {
      c.ActivarCapaColorRojo();
    }

    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.SeleccionandoObjetivo = true;
    BattleManager.Instance.HabilidadActiva = this;
  }

  protected override async Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
  {
    // Una sola aplicacion por uso, sin importar que haya en las casillas.
    List<Casilla> zona = ObtenerCasillasZona(scEstaUnidad);
    if (zona.Count == 0) { return; }
    Casilla casilla = casillaOrigenTrampas != null && zona.Contains(casillaOrigenTrampas) ? casillaOrigenTrampas : zona[0];

    await base.ResolverInterno(null, casilla);

    // Usarla termina el turno (como Vigilancia).
    BattleManager bm = BattleManager.Instance;
    if (bm != null && bm.unidadActiva == scEstaUnidad && !scEstaUnidad.TurnoInterrumpidoPorDerribo && scEstaUnidad.HP_actual > 0f)
    {
      bm.TerminarTurno();
    }
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaObjetivo)
  {
    ClaseAlabardero alabardero = scEstaUnidad as ClaseAlabardero;
    if (alabardero == null) { return; }

    List<Casilla> casillas = ObtenerCasillasZona(scEstaUnidad);
    if (casillas.Count == 0) { return; }

    // Una sola zona por Alabardero.
    TrampaZonaControl.DestruirTrampasDe(alabardero);
    float tamanoCasilla = GulekGulVfx.TamanoCasilla();
    Casilla central = casillas.Count > 1 ? casillas[1] : casillas[0];
    foreach (Casilla cas in casillas)
    {
      float retraso = Mathf.Min(0.4f, Vector3.Distance(cas.transform.position, central.transform.position) / Mathf.Max(0.01f, tamanoCasilla) * 0.12f);
      TrampaZonaControl trampa = cas.gameObject.AddComponent<TrampaZonaControl>();
      trampa.InicializarCreador(alabardero, retraso);
    }

    alabardero.ActivarZonaControl();

    // Puede llamarse una vez por unidad en la zona: el VFX sale una sola vez por uso.
    if (ultimoFrameVfx != Time.frameCount)
    {
      ultimoFrameVfx = Time.frameCount;
      AlabarderoVfx.ZonaDeControl(alabardero, casillas);
    }
  }

  private int ultimoFrameVfx = -1;

  public override void ActualizarDescripcion()
  {
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, AlabarderoComun.L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
    string reaccion = TerminoDescripcion(TerminoDescripcionId.Reaccion, AlabarderoComun.L("ataque básico de oportunidad", "basic opportunity attack", "ataque básico de oportunidade", "基础借机攻击"));
    string pen = (PenalizadorAtaqueReaccion > 0 ? $"-{PenalizadorAtaqueReaccion} {ataque}, " : string.Empty) + $"-{PenalizadorDanioReaccion}%";

    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Requisito, AlabarderoComun.L("Estar en la primera columna propia.", "Be in your own front column.", "Estar na primeira coluna própria.", "位于己方第一列。")),
      FilaGrilla(EtiquetaGrilla.Objetivo, AlabarderoComun.L(
        "Las 3 casillas enemigas del frente y la central de la columna del medio.",
        "The 3 enemy front cells and the central cell of the middle column.",
        "As 3 casas inimigas da frente e a central da coluna do meio.",
        "敌方前排3格及中列的中央格。")),
      FilaGrilla(EtiquetaGrilla.Reaccion, AlabarderoComun.L(
        $"El enemigo que entra a una casilla marcada recibe un {reaccion} ({pen} daño). Una vez por enemigo.",
        $"An enemy entering a marked cell takes a {reaccion} ({pen} damage). Once per enemy.",
        $"O inimigo que entra numa casa marcada recebe um {reaccion} ({pen} de dano). Uma vez por inimigo.",
        $"敌人进入标记格时受到一次{reaccion}（{pen} 伤害）。每名敌人一次。")),
      FilaGrilla(EtiquetaGrilla.Efecto, AlabarderoComun.L("Si impacta, el enemigo termina su turno.", "On a hit, the enemy's turn ends.", "Se acertar, o inimigo termina o turno.", "命中时，敌人回合结束。")),
      FilaGrilla(EtiquetaGrilla.Termina, TextoCancelacion()),
      FilaGrilla(EtiquetaGrilla.Limite, AlabarderoComun.L($"-1 {defensa} mientras está activa. No se puede intercambiar con él.", $"-1 {defensa} while active. Allies cannot swap with him.", $"-1 {defensa} enquanto ativa. Não é possível trocar com ele.", $"持续期间 {defensa} -1。不可与其互换位置。")),
      FilaGrilla(EtiquetaGrilla.Uso, AlabarderoComun.L("Termina el turno.", "Ends the turn.", "Termina o turno.", "结束回合。"))
    };

    txtDescripcion = ConstruirDescripcionGrilla(
      TituloNivelZona(),
      AlabarderoComun.L("Baja la alabarda y desafía a cualquiera a cruzar.", "Lowers the halberd and dares anyone to cross.", "Abaixa a alabarda e desafia qualquer um a cruzar.", "放低长戟，挑衅任何人越线。"),
      filas,
      proximaMejora: ProximaMejoraZona());
  }

  string TextoCancelacion()
  {
    if (PersisteAlFallar)
    {
      return AlabarderoComun.L("Al inicio de su próximo turno o al recibir daño.", "At the start of their next turn or when taking damage.", "No início do seu próximo turno ou ao receber dano.", "其下回合开始时或受到伤害时。");
    }
    if (PersisteAlRecibirDanio)
    {
      return AlabarderoComun.L("Al inicio de su próximo turno o si la reacción falla.", "At the start of their next turn or if the reaction misses.", "No início do seu próximo turno ou se a reação errar.", "其下回合开始时或反应未命中时。");
    }
    return AlabarderoComun.L("Al inicio de su próximo turno, si la reacción falla o al recibir daño.", "At the start of their next turn, if the reaction misses or when taking damage.", "No início do seu próximo turno, se a reação errar ou ao receber dano.", "其下回合开始时、反应未命中时或受到伤害时。");
  }

  string TituloNivelZona()
  {
    string t = AlabarderoComun.L("Zona de control", "Zone of Control", "Zona de controle", "控制区域");
    switch (NIVEL)
    {
      case 2: return t + " II";
      case 3: return t + " III";
      case 4: return t + " IV a";
      case 5: return t + " IV b";
      default: return t + " I";
    }
  }

  string ProximaMejoraZona()
  {
    if (!DebeMostrarProximaMejoraDescripcion()) { return null; }
    if (NIVEL == 1) { return AlabarderoComun.L("II: la reacción hace -15% daño.", "II: the reaction deals -15% damage.", "II: a reação causa -15% de dano.", "II：反应伤害 -15%。"); }
    if (NIVEL == 2) { return AlabarderoComun.L("III: la reacción sin -1 Ataque.", "III: no -1 Attack on the reaction.", "III: reação sem -1 Ataque.", "III：反应攻击不再 -1。"); }
    if (NIVEL == 3)
    {
      return AlabarderoComun.L("IV a: persiste si la reacción falla.\nIV b: persiste si recibe daño.", "IV a: persists if the reaction misses.\nIV b: persists when taking damage.", "IV a: persiste se a reação errar.\nIV b: persiste ao receber dano.", "IV a：反应未命中时保留。\nIV b：受到伤害时保留。");
    }
    return null;
  }
}
