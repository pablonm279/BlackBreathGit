using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Activa 3 (IDenClase 5): Golpe de Asta. Golpe contundente con el asta, con alcance melee normal.
public class GolpeDeAsta : HabilidadAtaqueAlabarda
{
  int dificultadFortaleza = 11;

  protected override bool UsaAlcanceAlabarda => false;

  public override void Awake()
  {
    ConfigurarAtaqueBase("Golpe de Asta");
    IDenClase = 5;
    costoAP = 2;
    esforzable = 1;
    tipoDanio = 3;
    daniodX = 4;
    penetracionArmadura = 0;
    ActualizarParametrosPorNivel();
    imHab = AlabarderoComun.CargarIcono("Alabardero_GolpeDeAsta");
    ActualizarDescripcion();
  }

  protected override void ActualizarParametrosPorNivel()
  {
    bonusAtaque = NIVEL == 5 ? 2 : 1;
    dificultadFortaleza = NIVEL >= 2 ? 12 : 11;
    XdDanio = NIVEL >= 3 ? 2 : 1;
    cooldownMax = NIVEL == 4 ? 1 : 2;
  }

  protected override async Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
  {
    ActualizarParametrosPorNivel();
    ClaseAlabardero alabardero = scEstaUnidad as ClaseAlabardero;
    Sprite poseAnterior = alabardero != null ? alabardero.AplicarPoseTemporal(true, alabardero.PoseGolpeDeAstaActual) : null;
    try
    {
      await base.ResolverInterno(Objetivos, casillaOrigenTrampas);
    }
    finally
    {
      alabardero?.RestaurarPoseTemporal(true, poseAnterior);
    }
  }

  protected override void ReproducirVfx(Unidad objetivo, int resultado, bool esSecundario)
  {
    AlabarderoVfx.GolpeDeAsta(scEstaUnidad, objetivo, resultado);
  }

  protected override void AlcanzarObjetivo(Unidad objetivo, int resultado, bool esSecundario)
  {
    if (objetivo == null || objetivo.HP_actual <= 0f) { return; }
    if (objetivo.TiradaSalvacion(1, dificultadFortaleza))
    {
      Estados.Aplicar_Aturdido(objetivo, 1, scEstaUnidad);
      AlabarderoVfx.Aturdido(objetivo);
    }
  }

  public override void ActualizarDescripcion()
  {
    ActualizarParametrosPorNivel();
    string danioTxt = TextoDanio(XdDanio, 4, 0, TerminoDescripcionId.DanioContundente, AlabarderoComun.L("daño Contundente", "Bludgeoning damage", "dano Contundente", "钝击伤害"), "dano_contundente");
    List<LineaDescripcionNormalizada> filas = FilasAtaqueBase(danioTxt);
    string fortaleza = TerminoDescripcion(TerminoDescripcionId.SalvacionFortaleza, AlabarderoComun.L("Fortaleza", "Fortitude", "Fortitude", "强韧"));
    string aturdido = TerminoDescripcion(TerminoDescripcionId.Aturdido, AlabarderoComun.L("Aturdido", "Stunned", "Atordoado", "眩晕"));
    filas.Add(FilaGrilla(EtiquetaGrilla.Salvacion, $"{fortaleza} DC {dificultadFortaleza}"));
    filas.Add(FilaGrilla(EtiquetaGrilla.SalvacionFallida, AlabarderoComun.L($"{aturdido} 1 turno.", $"{aturdido} for 1 turn.", $"{aturdido} por 1 turno.", $"{aturdido} 1回合。")));
    filas.Add(HuecoGrilla());
    filas.Add(FilaEsfuerzoGrilla(esforzable));

    txtDescripcion = ConstruirDescripcionGrilla(
      NombreConNivel("Golpe de Asta", "Shaft Strike", "Golpe de Haste", "杆击"),
      AlabarderoComun.L("Gira la alabarda y golpea con el regatón.", "Turns the halberd around and strikes with the butt.", "Gira a alabarda e golpeia com o conto.", "倒转长戟，以戟尾猛击。"),
      filas,
      mostrarIconoMelee: true,
      proximaMejora: ProximaMejora(
        AlabarderoComun.L("II: +1 a la dificultad.", "II: +1 to the DC.", "II: +1 na dificuldade.", "II：难度 +1。"),
        AlabarderoComun.L("III: 2d4 + Fuerza.", "III: 2d4 + Strength.", "III: 2d4 + Força.", "III：2d4 + 力量。"),
        AlabarderoComun.L("Enfriamiento 1.", "Cooldown 1.", "Recarga 1.", "冷却 1。"),
        AlabarderoComun.L("+2 Ataque en total.", "+2 Attack total.", "+2 Ataque no total.", "攻击共 +2。")));
  }
}
