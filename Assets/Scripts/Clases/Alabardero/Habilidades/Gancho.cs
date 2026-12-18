using System.Collections.Generic;
using UnityEngine;

// Activa 1 (IDenClase 3): Gancho. Engancha con la cuchilla trasera y arrastra al objetivo hacia el frente.
// Daño: 1d8 cortante + Fuerza (confirmado por Pablo el 2026-12-06).
public class Gancho : HabilidadAtaqueAlabarda
{
  int dificultadReflejos = 12;
  int stacksSangrado = 2;

  public override void Awake()
  {
    ConfigurarAtaqueBase("Gancho");
    IDenClase = 3;
    costoAP = 3;
    esforzable = 1;
    tipoDanio = 1;
    XdDanio = 1;
    daniodX = 8;
    penetracionArmadura = 0;
    ActualizarParametrosPorNivel();
    imHab = AlabarderoComun.CargarIcono("Alabardero_Gancho");
    ActualizarDescripcion();
  }

  protected override void ActualizarParametrosPorNivel()
  {
    bonusAtaque = NIVEL >= 2 ? 2 : 1;
    dificultadReflejos = NIVEL >= 3 ? 13 : 12;
    stacksSangrado = NIVEL == 4 ? 4 : 2;
    cooldownMax = NIVEL == 5 ? 2 : 3;
  }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
  {
    ActualizarParametrosPorNivel();
    if (obj is Unidad)
    {
      base.AplicarEfectosHabilidad(obj, tirada, nada);
    }
  }

  protected override void ReproducirVfx(Unidad objetivo, int resultado, bool esSecundario)
  {
    AlabarderoVfx.Gancho(scEstaUnidad, objetivo, resultado);
  }

  protected override void AlcanzarObjetivo(Unidad objetivo, int resultado, bool esSecundario)
  {
    if (objetivo == null || objetivo.HP_actual <= 0f) { return; }
    if (!objetivo.TiradaSalvacion(2, dificultadReflejos)) { return; } // TRUE = no se salva

    Estados.Aplicar_Sangrado(objetivo, stacksSangrado, scEstaUnidad);
    AplicarDesestabilizado(objetivo);
    Arrastrar(objetivo);
  }

  void AplicarDesestabilizado(Unidad unidad)
  {
    AlabarderoComun.AplicarBuff(unidad, AlabarderoComun.BuffDesestabilizado, false, 2, false, b =>
    {
      b.cantDefensa -= 2;
      b.cantAtaque -= 1;
    }, scEstaUnidad);
  }

  // Arrastre una columna hacia el frente, en la misma fila. Si la casilla esta ocupada por un enemigo, intercambian
  // y ambos quedan Desestabilizados (solo el objetivo original salva y sangra). En la primera columna no se mueve.
  void Arrastrar(Unidad objetivo)
  {
    Casilla origen = objetivo.CasillaPosicion;
    if (origen == null || origen.posX >= 3 || origen.ladoGO == null) { return; }
    if (objetivo.bGrande || objetivo.esInmobil) { return; }

    LadoManager lado = origen.ladoGO.GetComponent<LadoManager>();
    Casilla adelante = lado != null ? lado.ObtenerCasillaPorIndex(origen.posX + 1, origen.posY) : null;
    if (adelante == null) { return; }

    AlabarderoVfx.Arrastre(objetivo, VfxKit.Frente(scEstaUnidad));

    if (adelante.Presente == null)
    {
      objetivo.JalarUnidad(1);
      return;
    }

    Unidad ocupante = adelante.Presente.GetComponent<Unidad>();
    if (ocupante == null || ocupante == objetivo || ocupante.CasillaPosicion == null) { return; } // obstaculo: no hay arrastre
    if (ocupante.CasillaPosicion.lado != origen.lado || ocupante.bGrande || ocupante.esInmobil) { return; }
    if (EquipoEfectos.ResisteDesplazamiento(objetivo) || EquipoEfectos.ResisteDesplazamiento(ocupante))
    {
      _ = objetivo.GenerarTextoFlotante(TRADU.i != null ? TRADU.i.Traducir("Resiste") : "Resiste", new Color(0.75f, 0.75f, 0.75f), FloatingTextContext.Resist);
      return;
    }

    // Intercambio (mismo patron que el intercambio de aliados de Casilla.OnMouseDown).
    objetivo.CasillaForzadoaMover = adelante;
    ocupante.CasillaForzadoaMover = origen;
    objetivo.CasillaDeseadaMov = null;
    ocupante.CasillaDeseadaMov = null;
    objetivo.LiberarCasillasOcupadas(true);
    ocupante.LiberarCasillasOcupadas(true);

    AplicarDesestabilizado(ocupante);
  }

  public override void ActualizarDescripcion()
  {
    ActualizarParametrosPorNivel();
    string reflejos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, AlabarderoComun.L("Reflejos", "Reflex", "Reflexos", "反射"));
    string sangrado = TerminoDescripcion(TerminoDescripcionId.Sangrado, AlabarderoComun.L("Sangrado", "Bleed", "Sangramento", "流血"));
    string ataque = TerminoDescripcion(TerminoDescripcionId.Ataque, AlabarderoComun.L("Ataque", "Attack", "Ataque", "攻击"));
    string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, AlabarderoComun.L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
    string desestabilizado = TerminoDescripcion(TerminoDescripcionId.Debuff, AlabarderoComun.L("Desestabilizado", "Unbalanced", "Desestabilizado", "失衡"));

    string danioTxt = TextoDanio(1, 8, 0, TerminoDescripcionId.DanioCortante, AlabarderoComun.L("daño Cortante", "Slashing damage", "dano Cortante", "劈砍伤害"), "dano_cortante");

    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Danio, danioTxt),
      FilaGrilla(EtiquetaGrilla.Objetivo, TextoAlcance()),
      HuecoGrilla(),
      FilaGrilla(EtiquetaGrilla.TiradaAtaque, TextoTiradaFuerza()),
      FilaCriticoPifiaGrilla(PorcentajeCritico()),
      FilaGrilla(EtiquetaGrilla.Salvacion, $"{reflejos} DC {dificultadReflejos}"),
      FilaGrilla(EtiquetaGrilla.SalvacionFallida, AlabarderoComun.L(
        $"{sangrado} {stacksSangrado}, {desestabilizado} 2 turnos (-2 {defensa}, -1 {ataque}) y es arrastrado 1 columna al frente.",
        $"{sangrado} {stacksSangrado}, {desestabilizado} for 2 turns (-2 {defensa}, -1 {ataque}) and is dragged 1 column forward.",
        $"{sangrado} {stacksSangrado}, {desestabilizado} por 2 turnos (-2 {defensa}, -1 {ataque}) e é arrastado 1 coluna à frente.",
        $"{sangrado} {stacksSangrado}，{desestabilizado} 2回合（{defensa} -2，{ataque} -1），并被向前拖拽一列。")),
      FilaGrilla(EtiquetaGrilla.Trayecto, AlabarderoComun.L(
        "Si hay un enemigo adelante, intercambian y ambos quedan Desestabilizados.",
        "If an enemy is in front, they swap and both become Unbalanced.",
        "Se houver um inimigo à frente, trocam de lugar e ambos ficam Desestabilizados.",
        "若前方有敌人，两者互换且都陷入失衡。")),
      HuecoGrilla(),
      FilaEsfuerzoGrilla(esforzable)
    };

    txtDescripcion = ConstruirDescripcionGrilla(
      NombreConNivel("Gancho", "Hook", "Gancho", "钩拽"),
      AlabarderoComun.L("La cuchilla trasera engancha y tira del enemigo hacia la línea.", "The back spike hooks the enemy and pulls them into line.", "A lâmina traseira engancha e puxa o inimigo para a linha.", "以戟背钩刃钩住敌人，拖向战线。"),
      filas,
      mostrarIconoMelee: true,
      proximaMejora: ProximaMejora(
        AlabarderoComun.L("II: +1 Ataque.", "II: +1 Attack.", "II: +1 Ataque.", "II：攻击 +1。"),
        AlabarderoComun.L("III: +1 a la dificultad.", "III: +1 to the DC.", "III: +1 na dificuldade.", "III：难度 +1。"),
        AlabarderoComun.L("Sangrado 4.", "Bleed 4.", "Sangramento 4.", "流血 4。"),
        AlabarderoComun.L("Enfriamiento 2.", "Cooldown 2.", "Recarga 2.", "冷却 2。")));
  }
}
