using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Activa 4 (IDenClase 6): Fanfarronear. Presume de sus hazañas ante los aliados (el Alabardero queda excluido).
// Cada aliado tira Salvacion Mental: si la supera queda Desafiado; si falla queda Molesto.
// Por cada aliado Desafiado, el Alabardero gana un stack de Desafiando con la misma duracion.
public class Fanfarronear : Habilidad
{
  const int DuracionDesafiado = 2;

  public override void Awake()
  {
    nombre = "Fanfarronear";
    IDenClase = 6;
    costoAP = 2;
    costoPM = 0;
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = true;
    enArea = 0;
    esforzable = 0;
    esCargable = false;
    esMelee = false;
    esHostil = false;
    cooldownMax = 4;
    bAfectaObstaculos = false;
    imHab = AlabarderoComun.CargarIcono("Alabardero_Fanfarronear");
    ActualizarDescripcion();
  }

  int Dificultad => NIVEL >= 2 ? 10 : 11;
  int CritDadoDesafiado => NIVEL == 4 ? 4 : 2;        // +1 = +5 pp de critico
  int CritDanioDesafiado => NIVEL >= 3 ? 15 : 10;     // N3 en adelante: +15% daño critico
  bool AplicaMolesto => NIVEL != 5;

  Casilla Origen;
  private readonly List<Unidad> aliadosDesafiadosEnUso = new List<Unidad>();
  private bool vfxGritoPendiente;

  void ReproducirGritoSiPendiente()
  {
    if (!vfxGritoPendiente) { return; }
    vfxGritoPendiente = false;
    AlabarderoVfx.Fanfarronear(scEstaUnidad);
  }

  // Preview: casillas de todas las unidades afectadas (habilidad zonal).
  protected override List<Casilla> ObtenerCasillasPreviewIcono(Casilla objetivo)
  {
    return lCasillasafectadas.Contains(objetivo) ? CasillasPreviewUnidadesPosibles() : null;
  }

  public override void Activar()
  {
    Origen = scEstaUnidad.CasillaPosicion;
    lCasillasafectadas = new List<Casilla>();
    List<Unidad> aliados = new List<Unidad>();

    if (Origen != null && Origen.ladoGO != null)
    {
      foreach (Transform child in Origen.ladoGO.transform)
      {
        Casilla c = child.GetComponent<Casilla>();
        if (c == null) { continue; }
        lCasillasafectadas.Add(c);
        c.ActivarCapaColorAzul();
        Unidad u = c.Presente != null ? c.Presente.GetComponent<Unidad>() : null;
        if (u != null && u != scEstaUnidad && u.HP_actual > 0f && !aliados.Contains(u)) { aliados.Add(u); }
      }
    }

    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = aliados;
    BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
    BattleManager.Instance.SeleccionandoObjetivo = true;
    BattleManager.Instance.HabilidadActiva = this;
  }

  protected override async Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
  {
    aliadosDesafiadosEnUso.Clear();
    vfxGritoPendiente = true;
    if (Objetivos != null) { Objetivos.RemoveAll(o => o is Unidad u && u == scEstaUnidad); }

    ClaseAlabardero alabardero = scEstaUnidad as ClaseAlabardero;
    Sprite poseAnterior = alabardero != null ? alabardero.AplicarPoseTemporal(false, alabardero.PoseFanfarronearActual) : null;
    if (alabardero != null)
    {
      // La frase sale por el sistema de banter de combate (globo con retrato), no como texto flotante.
      // Emitir se descarta si el panel de descripcion izquierdo sigue abierto (queda fijado al elegir la
      // habilidad y base.Resolver recien lo cierra despues): se cierra antes, igual que hace base.Resolver.
      BattleManager.Instance?.OcultarPanelDescripcionHabilidad(this, true);
      string frase = FraseFanfarronear();
      float duracion = Mathf.Clamp(4f + Mathf.Max(0, frase.Length - 70) * 0.018f, 4f, 5.5f) + 1.5f; // misma regla que BanterBattleDirector
      BanterBattleUI.Emitir(alabardero, frase, duracion, 2, false);
    }

    try
    {
      await base.ResolverInterno(Objetivos, casillaOrigenTrampas);
    }
    finally
    {
      alabardero?.RestaurarPoseTemporal(false, poseAnterior);
    }

    ReproducirGritoSiPendiente(); // sin aliados no hubo impacto: el grito igual se ve

    // Desafiando: un stack por aliado Desafiado, misma duracion.
    for (int i = 0; i < aliadosDesafiadosEnUso.Count; i++)
    {
      AlabarderoComun.AplicarBuff(scEstaUnidad, AlabarderoComun.BuffDesafiando, true, DuracionDesafiado, true, b =>
      {
        b.cantCritDado += 1;
        b.cantCritDaño += 5;
      }, scEstaUnidad);
    }
    aliadosDesafiadosEnUso.Clear();
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaObjetivo)
  {
    Unidad aliado = obj as Unidad;
    if (aliado == null || aliado == scEstaUnidad || aliado.HP_actual <= 0f) { return; }
    if (aliado.CasillaPosicion == null || scEstaUnidad.CasillaPosicion == null || aliado.CasillaPosicion.lado != scEstaUnidad.CasillaPosicion.lado) { return; }

    ReproducirGritoSiPendiente();
    bool falla = aliado.TiradaSalvacion(3, Dificultad); // TRUE = no se salva
    if (!falla)
    {
      int critDado = CritDadoDesafiado;
      int critDanio = CritDanioDesafiado;
      Buff desafiado = AlabarderoComun.AplicarBuff(aliado, AlabarderoComun.BuffDesafiado, true, DuracionDesafiado, false, b =>
      {
        b.cantCritDado += critDado;
        b.cantCritDaño += critDanio;
      }, scEstaUnidad);
      if (desafiado != null) { aliadosDesafiadosEnUso.Add(aliado); AlabarderoVfx.Desafiado(aliado); }
    }
    else if (AplicaMolesto)
    {
      AlabarderoVfx.Molesto(aliado);
      AlabarderoComun.AplicarBuff(aliado, AlabarderoComun.BuffMolesto, false, 1, false, b =>
      {
        b.cantAtaque -= 1;
        b.cantTsMental -= 2;
      }, scEstaUnidad);
    }
  }

  string FraseFanfarronear()
  {
    switch (Random.Range(0, 4))
    {
      case 0: return AlabarderoComun.L("¡Mirad y aprended!", "Watch and learn!", "Olhem e aprendam!", "看好了，学着点！");
      case 1: return AlabarderoComun.L("¿Alguien lleva la cuenta? Yo sí.", "Is anyone keeping score? I am.", "Alguém está contando? Eu estou.", "有人在记分吗？我在记。");
      case 2: return AlabarderoComun.L("Intentad no quedar tan atrás.", "Try not to fall too far behind.", "Tentem não ficar tão para trás.", "尽量别落后太多。");
      default: return AlabarderoComun.L("Esto, señores, es linaje.", "This, gentlefolk, is breeding.", "Isto, senhores, é linhagem.", "诸位，这就是血统。");
    }
  }

  public override void ActualizarDescripcion()
  {
    string mental = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, AlabarderoComun.L("Mental", "Mental", "Mental", "精神"));
    string critico = TerminoDescripcion(TerminoDescripcionId.Critico, AlabarderoComun.L("crítico", "crit", "crítico", "暴击"));
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string desafiado = TerminoDescripcion(TerminoDescripcionId.Bonificacion, AlabarderoComun.L("Desafiado", "Challenged", "Desafiado", "受激"));
    string molesto = TerminoDescripcion(TerminoDescripcionId.Debuff, AlabarderoComun.L("Molesto", "Annoyed", "Irritado", "恼怒"));
    string desafiando = TerminoDescripcion(TerminoDescripcionId.Bonificacion, AlabarderoComun.L("Desafiando", "Challenging", "Desafiando", "挑衅中"));

    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Objetivo, AlabarderoComun.L("Todos los aliados.", "All allies.", "Todos os aliados.", "所有友军。")),
      FilaGrilla(EtiquetaGrilla.Salvacion, $"{mental} DC {Dificultad}"),
      FilaGrilla(EtiquetaGrilla.Efecto, AlabarderoComun.L(
        $"Si la supera: {desafiado} 2 turnos (+{CritDadoDesafiado * 5}% {critico}, +{CritDanioDesafiado}% daño {critico}).",
        $"On a success: {desafiado} for 2 turns (+{CritDadoDesafiado * 5}% {critico} chance, +{CritDanioDesafiado}% {critico} damage).",
        $"Se passar: {desafiado} por 2 turnos (+{CritDadoDesafiado * 5}% de {critico}, +{CritDanioDesafiado}% de dano {critico}).",
        $"成功：{desafiado} 2回合（{critico}率 +{CritDadoDesafiado * 5}%，{critico}伤害 +{CritDanioDesafiado}%）。"))
    };
    if (AplicaMolesto)
    {
      filas.Add(FilaGrilla(EtiquetaGrilla.SalvacionFallida, AlabarderoComun.L(
        $"{molesto} 1 turno (-1 {ataque}, -2 a Salvaciones {mental}).",
        $"{molesto} for 1 turn (-1 {ataque}, -2 to {mental} saves).",
        $"{molesto} por 1 turno (-1 {ataque}, -2 em Salvaguardas {mental}).",
        $"{molesto} 1回合（{ataque} -1，{mental}豁免 -2）。")));
    }
    filas.Add(FilaGrilla(EtiquetaGrilla.Bonificacion, AlabarderoComun.L(
      $"Gana 1 {desafiando} por aliado Desafiado (+5% {critico}, +5% daño {critico}).",
      $"Gains 1 {desafiando} per Challenged ally (+5% {critico} chance, +5% {critico} damage).",
      $"Ganha 1 {desafiando} por aliado Desafiado (+5% de {critico}, +5% de dano {critico}).",
      $"每名受激友军给予1层{desafiando}（{critico}率 +5%，{critico}伤害 +5%）。")));

    txtDescripcion = ConstruirDescripcionGrilla(
      TituloNivel(),
      AlabarderoComun.L("Nadie pelea como él, y se encarga de que todos lo sepan.", "No one fights like him, and he makes sure everyone knows.", "Ninguém luta como ele, e ele garante que todos saibam.", "没人能像他那样战斗——他也确保人人皆知。"),
      filas,
      proximaMejora: ProximaMejoraTexto());
  }

  string TituloNivel()
  {
    string t = AlabarderoComun.L("Fanfarronear", "Brag", "Fanfarronar", "夸耀");
    switch (NIVEL)
    {
      case 2: return t + " II";
      case 3: return t + " III";
      case 4: return t + " IV a";
      case 5: return t + " IV b";
      default: return t + " I";
    }
  }

  string ProximaMejoraTexto()
  {
    if (!DebeMostrarProximaMejoraDescripcion()) { return null; }
    if (NIVEL == 1) { return AlabarderoComun.L("II: dificultad 10.", "II: DC 10.", "II: dificuldade 10.", "II：难度 10。"); }
    if (NIVEL == 2) { return AlabarderoComun.L("III: Desafiado da +15% daño crítico.", "III: Challenged grants +15% crit damage.", "III: Desafiado dá +15% de dano crítico.", "III：受激提供暴击伤害 +15%。"); }
    if (NIVEL == 3)
    {
      return AlabarderoComun.L("IV a: Desafiado da +20% probabilidad de crítico.\nIV b: fallar no da Molesto.", "IV a: Challenged grants +20% crit chance.\nIV b: failing no longer annoys.", "IV a: Desafiado dá +20% de chance de crítico.\nIV b: falhar não causa Irritado.", "IV a：受激提供暴击率 +20%。\nIV b：失败不再恼怒。");
    }
    return null;
  }
}
