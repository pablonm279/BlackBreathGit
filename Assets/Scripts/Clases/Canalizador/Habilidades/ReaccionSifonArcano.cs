using UnityEngine;

public class ReaccionSifonArcano : Reaccion
{
  private CanalizadorVfx marca;

  void Start()
  {
    int NIVEL = variableUnidad.GetComponent<SifonArcano>().NIVEL;
    TipoTrigger = 5;
    usos = 3;
    if (NIVEL == 5) { usos++; }

    permanente = true;
    scEstaUnidad = gameObject.GetComponent<Unidad>();
    marca = CanalizadorVfx.Marcar(scEstaUnidad);
    nombre = "Sifón Arcano";



    descripcion = $"Reacción: Al final de cada turno recibirá daño arcano, incrementado por la cantidad de Residuos de Energía presentes.";
    if (TRADU.i.nIdioma == 2) // agrega la traducción a inglés
    {
      descripcion = "Reaction: At the end of each turn, receives arcane damage increased by the number of Energy Residues present.";
    }
    else if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      descripcion = "反应：每回合结束时受到奥术伤害，伤害会随场上存在的能量残留数量提升。";
    }
    else if (TRADU.i.nIdioma == 3)
    {
      descripcion = "Reacao: No fim de cada turno, recebe dano arcano aumentado pela quantidade de Residuos de Energia presentes.";
    }

  }

  public async override void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0, float variableFlexible2 = 0)
  {
    if (usos <= 0 || !(variableUnidad is ClaseCanalizador canalizador) || canalizador == null)
    {
      return;
    }

    int cantidadResiduos = 0;
    foreach (Casilla casilla in BattleManager.Instance.lCasillasTotal)
    {
      Trampa trampa = casilla.GetComponent<Trampa>();
      if (trampa != null && trampa.nombre == "Residuo Energetico")
      {
        cantidadResiduos++;
      }
    }

    Unidad objetivo = scEstaUnidad;
    bool ultimoPulso = --usos == 0;
    if (objetivo != null && objetivo.HP_actual >= 1f)
    {
      float danioBase = SuerteCombate.TirarDanioUnity(scEstaUnidad, 1, 10) + SifonArcano.ObtenerBonusDanioBase(NIVEL);
      Vector3 origenAbsorcion = VfxKit.Pecho(objetivo, 0.55f);
      CanalizadorVfx.Pulso(objetivo, 0.72f);
      objetivo.RecibirDanio(danioBase * (1 + cantidadResiduos), 8, false, canalizador);

      // En el último pulso, esperar el resultado del daño antes de quitar la reacción.
      await BattleManager.DelayCombateAsync(1150);
      if (this != null && objetivo != null && canalizador != null && objetivo.HP_actual < 1f
          && objetivo.ultimaUnidadQueLeHizoDanio == canalizador)
      {
        OtorgarEnergiaAbsorbida(canalizador);
        CanalizadorVfx.Absorber(origenAbsorcion, canalizador);
      }
    }

    if (ultimoPulso && this != null)
    {
      Destroy(this);
    }
  }

  private void OnDestroy()
  {
    if (marca != null) { marca.LiberarMarca(); }
  }

  private static void OtorgarEnergiaAbsorbida(ClaseCanalizador canalizador)
  {
    Buff buff = new Buff();
    buff.buffNombre = "Energía Absorbida";
    buff.boolfDebufftBuff = true;
    buff.DuracionBuffRondas = -1;
    buff.cantDanioPorcentaje += 10;
    buff.cantAPMax += 1;
    buff.AplicarBuff(canalizador);
    ComponentCopier.CopyComponent(buff, canalizador.gameObject);
    canalizador.CambiarEnergia(1);
  }
}
