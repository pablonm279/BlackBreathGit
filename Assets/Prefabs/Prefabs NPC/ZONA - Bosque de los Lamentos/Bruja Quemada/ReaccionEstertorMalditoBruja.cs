using System.Threading.Tasks;
using UnityEngine;

public class ReaccionEstertorMalditoBruja : Reaccion
{
  private const int DCMental = 12;
  private const int DadosCantidad = 2;
  private const int DadosCaras = 6;
  private const int TipoDanioNecrotico = 9;

  void Start()
  {
    TipoTrigger = 3;
    usos = 1;
    permanente = true;
    nombre = "Estertor Maldito";
    scEstaUnidad = GetComponent<Unidad>();
    descripcion = TRADU.i != null
      ? TRADU.i.Traducir("Reacción: al morir, quien asesta el golpe final debe superar TS Mental 12 o recibe 2d6 daño necrótico.")
      : "Reacción: al morir, quien asesta el golpe final debe superar TS Mental 12 o recibe 2d6 daño necrótico.";
  }

  public async override void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0, float variableFlexible2 = 0)
  {
    if (BattleManager.Instance == null || scEstaUnidad == null)
    {
      return;
    }

    Unidad asesino = scEstaUnidad.ultimaUnidadQueLeHizoDanio != null
      ? scEstaUnidad.ultimaUnidadQueLeHizoDanio
      : BattleManager.Instance.unidadActiva;
    if (asesino == null || asesino == scEstaUnidad || asesino.HP_actual <= 0)
    {
      ConsumirUso();
      return;
    }

    var origenEstertor = VfxKit.Pecho(scEstaUnidad,.60f);
    var secuencia = SecuenciaNPC.De(scEstaUnidad);
        int marca = secuencia?.PrepararContacto("Estertor", .26f) ?? 0;
    BrujaQuemadaVfx.Preparar(scEstaUnidad, EnemigoSoporteVfx.ColorNecro, .26f);
    await BattleManager.DelayCombateAsync(260);
        secuencia?.ResolverContacto(marca, true);

    BattleManager.Instance.EscribirLog(scEstaUnidad.uNombre + TRADU.i.Traducir(" reacciona con ") + nombre + ".");

    bool fallaSalvacion = asesino.TiradaSalvacion(3, DCMental);
    if (fallaSalvacion)
    {
      BrujaQuemadaVfx.Estertor(origenEstertor, asesino);
      int danio = TiradaDeDados.TirarDanio(scEstaUnidad, DadosCantidad, DadosCaras);
      AudioCombateVariado.Sonar("AudioNPC/Acciones/IACondenaFerozBruja", .54f, .22f);
      asesino.RecibirDanio(danio, TipoDanioNecrotico, false, scEstaUnidad);
    }
    else
    {
      BrujaQuemadaVfx.Resistencia(asesino);
      BattleManager.Instance.EscribirLog(asesino.uNombre + TRADU.i.Traducir(" resiste el estertor maldito."));
    }

    ConsumirUso();
  }

  private void ConsumirUso()
  {
    usos--;
    if (usos <= 0)
    {
      Destroy(this);
    }
  }

}
