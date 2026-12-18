using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Base de los ataques melee del Alabardero: objetivo con Alcance de alabarda (o alcance normal),
// tirada de Fuerza y, si corresponde, Ataques en linea (un objetivo secundario con la misma tirada natural).
public abstract class HabilidadAtaqueAlabarda : Habilidad
{
  const string RutaImpactoAlcance = "Alabardero/Poses/alabardero_impacto_alcance";

  [SerializeField] protected int bonusAtaque;   // el nombre lo lee Habilidad.ObtenerBonusAtaque para la probabilidad
  [SerializeField] protected int XdDanio = 1;
  [SerializeField] protected int daniodX = 8;
  [SerializeField] protected int bonusDanioPlano;
  [SerializeField] protected int tipoDanio = 2; //1: Cortante - 2: Perforante - 3: Contundente
  [SerializeField] protected int criticoRangoHab;

  protected AlabarderoComun.AlcanceMelee alcanceActual;
  protected Casilla Origen;

  protected virtual bool UsaAlcanceAlabarda => true;
  protected virtual bool UsaAtaquesEnLinea => false;
  protected virtual bool IgnoraArmaduraTotal => false;

  protected void ConfigurarAtaqueBase(string nombreHabilidad)
  {
    nombre = nombreHabilidad;
    costoPM = 0;
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    esZonal = false;
    enArea = 0;
    esCargable = false;
    esMelee = true;
    esHostil = true;
    bAfectaObstaculos = true;
    tipoPorcentaje = 1;
  }

  public override void Activar()
  {
    ActualizarParametrosPorNivel();
    Origen = scEstaUnidad != null ? scEstaUnidad.CasillaPosicion : null;
    if (Origen == null) { return; }

    alcanceActual = AlabarderoComun.CalcularAlcance(scEstaUnidad, UsaAlcanceAlabarda);
    AlabarderoComun.PrepararObjetivosMelee(this, alcanceActual);

    BattleManager.Instance.SeleccionandoObjetivo = true;
    BattleManager.Instance.HabilidadActiva = this;
  }

  protected override async Task EsperarPreImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
  {
    UnidadAnimacionIlustrada animacion = null;
    if (objetivos?.Count == 1 && objetivos[0] is Unidad objetivo && UsaImpactoDeAlcance(objetivo)
        && scEstaUnidad != null && scEstaUnidad.TryGetComponent(out UnidadPoseController controlador)
        && controlador.targetImage != null)
    {
      Sprite impacto = (scEstaUnidad as ClaseAlabardero)?.PoseImpactoAlcanceAlternativa
        ?? Resources.Load<Sprite>(RutaImpactoAlcance);
      if (impacto != null)
      {
        animacion = controlador.targetImage.GetComponent<UnidadAnimacionIlustrada>();
        animacion?.EsperarImpactoHabilidad(spriteImpactoAlternativo: impacto);
      }
    }

    await base.EsperarPreImpactoAsync(objetivos, casillaOrigenTrampas);
    animacion?.ConfirmarImpactoHabilidad();
  }

  bool UsaImpactoDeAlcance(Unidad objetivo)
  {
    return UsaAlcanceAlabarda && UsaPoseAtaqueMeleeSostenida && objetivo != null
      && alcanceActual.EsCasillaDeColumnaExtra(objetivo.CasillaPosicion);
  }

  // Approach melee (MeleeApproachMover): si el objetivo esta detras del frente (columna extra de la alabarda),
  // devuelve la casilla del frente (columna normal) en su misma fila; si no, null y el approach es el normal.
  public Casilla ObtenerDestinoApproach(Unidad objetivo)
  {
    Casilla cas = objetivo != null ? objetivo.CasillaPosicion : null;
    if (cas == null || alcanceActual.columnaNormalPosX <= 0 || !alcanceActual.EsCasillaDeColumnaExtra(cas)) { return null; }

    LadoManager lado = cas.ladoGO != null ? cas.ladoGO.GetComponent<LadoManager>() : null;
    return lado != null ? lado.ObtenerCasillaPorIndex(alcanceActual.columnaNormalPosX, cas.posY) : null;
  }

  public static Casilla ObtenerFrenteVisual(Casilla objetivo)
  {
    if (objetivo == null) return null;

    const int primeraColumna = 3;
    LadoManager lado = objetivo.ladoGO != null ? objetivo.ladoGO.GetComponent<LadoManager>() : null;
    return lado != null ? lado.ObtenerCasillaPorIndex(primeraColumna, objetivo.posY) : null;
  }

  protected virtual void ActualizarParametrosPorNivel() { }

  public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
  {
    if (obj is Unidad objetivo)
    {
      int resultado = EjecutarImpacto(objetivo, tirada, false, 0, 0);

      if (UsaAtaquesEnLinea && resultado != -1 && scEstaUnidad != null)
      {
        int nivelLinea = AlabarderoComun.NivelPasiva<REPRESENTACIONAtaquesEnLinea>(scEstaUnidad);
        if (nivelLinea > 0)
        {
          // Si la habilidad se activo desde otro lado (sin Activar), recalcula el alcance.
          if (alcanceActual.casillas == null || alcanceActual.casillas.Count == 0)
          {
            alcanceActual = AlabarderoComun.CalcularAlcance(scEstaUnidad, UsaAlcanceAlabarda);
          }

          Unidad secundario = AlabarderoComun.ObtenerObjetivoEnLinea(scEstaUnidad, objetivo, alcanceActual);
          if (secundario != null)
          {
            AlabarderoVfx.LineaEntreObjetivos(objetivo, secundario);
            ReiniciarResistenciaMagica();
            EjecutarImpacto(secundario, tirada, true,
              REPRESENTACIONAtaquesEnLinea.PenalizadorAtaque(nivelLinea),
              REPRESENTACIONAtaquesEnLinea.PenalizadorDanioPorcentaje(nivelLinea),
              REPRESENTACIONAtaquesEnLinea.PermiteCritico(nivelLinea));
          }
        }
      }
    }
    else if (obj is Obstaculo obstaculo)
    {
      float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza + bonusDanioPlano;
      danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);
      obstaculo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
    }
  }

  // Devuelve el resultado de TiradaAtaque (-1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico).
  protected int EjecutarImpacto(Unidad objetivo, int tirada, bool esSecundario, int penalizadorAtaque, int penalizadorDanioPct, bool permiteCriticoSecundario = false, bool gastarAPPorPifia = true)
  {
    if (objetivo == null || scEstaUnidad == null)
    {
      return 0;
    }

    float defensaObjetivo = objetivo.ObtenerdefensaActual();
    float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
    if (esSecundario && !permiteCriticoSecundario)
    {
      criticoRango = -50f; // el secundario no puede criticar: se resuelve contra la Defensa
    }

    int resultado = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque + ModificadorAtaqueExtra(objetivo) - penalizadorAtaque, criticoRango, objetivo, 0);
    ReproducirVfx(objetivo, resultado, esSecundario);

    if (resultado == -1)
    {
      objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
      if (!esSecundario && gastarAPPorPifia) { scEstaUnidad.EstablecerAPActualA(0); }
      AlFallar(objetivo, esSecundario);
    }
    else if (resultado == 0)
    {
      objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
      AlFallar(objetivo, esSecundario);
    }
    else
    {
      float danio = CalcularDanioBase(objetivo, esSecundario);
      danio = danio / 100f * (100f + scEstaUnidad.mod_DanioPorcentaje + ModificadorDanioPorcentajeExtra(objetivo) - penalizadorDanioPct);
      if (resultado == 1) { danio -= danio / 2f; }

      bool critico = resultado == 3;
      AplicarDanio(objetivo, danio, critico, esSecundario);
      AlcanzarObjetivo(objetivo, resultado, esSecundario);
    }

    objetivo.AplicarDebuffPorAtaquesreiterados(1);
    return resultado;
  }

  // Ataque de oportunidad (Zona de control): fuera del Resolver normal, durante el turno enemigo.
  // Sin Ataques en linea. Devuelve el resultado de la tirada.
  public int EjecutarReaccionOportunidad(Unidad objetivo, int penalizadorAtaque, int penalizadorDanioPct)
  {
    if (objetivo == null || scEstaUnidad == null) { return 0; }
    ActualizarParametrosPorNivel();

    BattleManager bm = BattleManager.Instance;
    bool reemplazoHabilidadActiva = bm != null && bm.HabilidadActiva == null;
    if (reemplazoHabilidadActiva) { bm.HabilidadActiva = this; } // TiradaAtaque consulta HabilidadActiva.esMelee

    int penetracionAnterior = scEstaUnidad.penetracionArmaduraHabilidadActual;
    ContextoHabilidadAtacante contextoAnterior = scEstaUnidad.contextoHabilidadActual;
    scEstaUnidad.penetracionArmaduraHabilidadActual = Mathf.Max(0, penetracionArmadura);
    scEstaUnidad.contextoHabilidadActual = new ContextoHabilidadAtacante { valido = true, melee = true, area = false, magico = false };
    bool sesionContraataque = scEstaUnidad.modsArma != null && scEstaUnidad.modsArma.IniciarAtaque(true, false, true);

    int resultado = 0;
    try
    {
      ReiniciarResistenciaMagica();
      int tirada = SuerteCombate.TirarD20(scEstaUnidad);
      AudioClases.Evento(scEstaUnidad, nameof(AtaqueAlabarda), .62f, .15f);
      resultado = EjecutarImpacto(objetivo, tirada, false, penalizadorAtaque, penalizadorDanioPct, false, false);
    }
    finally
    {
      if (sesionContraataque && scEstaUnidad.modsArma != null) { scEstaUnidad.modsArma.FinalizarAtaque(); }
      scEstaUnidad.penetracionArmaduraHabilidadActual = penetracionAnterior;
      scEstaUnidad.contextoHabilidadActual = contextoAnterior;
      if (reemplazoHabilidadActiva && bm != null && bm.HabilidadActiva == this) { bm.HabilidadActiva = null; }
    }

    return resultado;
  }

  protected virtual float CalcularDanioBase(Unidad objetivo, bool esSecundario)
  {
    return TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza + bonusDanioPlano;
  }

  protected virtual void AplicarDanio(Unidad objetivo, float danio, bool critico, bool esSecundario)
  {
    objetivo.RecibirDanio(danio, tipoDanio, critico, scEstaUnidad, 0, IgnoraArmaduraTotal);
  }

  // VFX procedural del golpe (tambien en fallo y pifia). Cada ataque lo reemplaza por el suyo.
  protected virtual void ReproducirVfx(Unidad objetivo, int resultado, bool esSecundario)
  {
    AlabarderoVfx.Alabardazo(scEstaUnidad, objetivo, resultado, esSecundario);
  }

  protected virtual int ModificadorAtaqueExtra(Unidad objetivo) { return 0; }
  protected virtual int ModificadorDanioPorcentajeExtra(Unidad objetivo) { return 0; }

  // Golpe, roce o critico (resultado 1..3), despues de aplicar el daño.
  protected virtual void AlcanzarObjetivo(Unidad objetivo, int resultado, bool esSecundario) { }
  protected virtual void AlFallar(Unidad objetivo, bool esSecundario) { }

  // ------------------------------------------------------------------ Descripcion
  protected string TextoAlcance()
  {
    return UsaAlcanceAlabarda
      ? AlabarderoComun.L("Cuerpo a cuerpo, Alcance de alabarda", "Melee, Halberd Reach", "Corpo a corpo, Alcance de alabarda", "近战，长戟距离")
      : AlabarderoComun.L("Cuerpo a cuerpo", "Melee", "Corpo a corpo", "近战");
  }

  protected string TextoTiradaFuerza()
  {
    var statsUI = ObtenerStatsDescripcionUI();
    string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, AlabarderoComun.L("Fuerza", "Strength", "Força", "力量"));
    string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, AlabarderoComun.L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
    string valor = TerminoDescripcion(TerminoDescripcionId.ValorAtributo, statsUI.Fuerza.ToString());
    return $"1d20 + {fuerza} ({valor}){FormatoModificadorDescripcion(statsUI.Ataque)}{FormatoModificadorDescripcion(bonusAtaque)} vs {defensa}";
  }

  protected string TextoDanio(int dados, int caras, int plano, string idTipo, string textoTipo, string sprite)
  {
    var statsUI = ObtenerStatsDescripcionUI();
    string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, AlabarderoComun.L("Fuerza", "Strength", "Força", "力量"));
    string valor = TerminoDescripcion(TerminoDescripcionId.ValorAtributo, statsUI.Fuerza.ToString());
    string rango = TerminoDescripcion($"dice:{dados}:{caras}", FormatearRangoDados(dados, caras));
    string extra = plano != 0 ? FormatoModificadorDescripcion(plano) : string.Empty;
    return $"{rango}{extra} + {fuerza} ({valor}) {TerminoDescripcion(idTipo, textoTipo, sprite)}";
  }

  protected int PorcentajeCritico()
  {
    var statsUI = ObtenerStatsDescripcionUI();
    int criticoBaseMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
    return Mathf.Clamp(21 - criticoBaseMin, 0, 20) * 5;
  }

  protected List<LineaDescripcionNormalizada> FilasAtaqueBase(string textoDanio)
  {
    List<LineaDescripcionNormalizada> filas = new List<LineaDescripcionNormalizada>
    {
      FilaGrilla(EtiquetaGrilla.Danio, textoDanio),
      FilaGrilla(EtiquetaGrilla.Objetivo, TextoAlcance()),
      HuecoGrilla(),
      FilaGrilla(EtiquetaGrilla.TiradaAtaque, TextoTiradaFuerza()),
      FilaCriticoPifiaGrilla(PorcentajeCritico())
    };

    if (penetracionArmadura > 0 && !IgnoraArmaduraTotal)
    {
      filas.Add(FilaGrilla(EtiquetaGrilla.Penetracion, TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura, penetracionArmadura.ToString())));
    }
    return filas;
  }

  protected string NombreConNivel(string es, string en, string pt, string zh)
  {
    string baseNombre = AlabarderoComun.L(es, en, pt, zh);
    switch (NIVEL)
    {
      case 2: return baseNombre + " II";
      case 3: return baseNombre + " III";
      case 4: return baseNombre + " IV a";
      case 5: return baseNombre + " IV b";
      default: return NIVEL >= 1 ? baseNombre + " I" : baseNombre;
    }
  }

  protected string ProximaMejora(string n1, string n2, string n4a, string n4b)
  {
    if (!DebeMostrarProximaMejoraDescripcion()) { return null; }
    if (NIVEL == 1) { return n1; }
    if (NIVEL == 2) { return n2; }
    if (NIVEL == 3) { return AlabarderoComun.L("IV a: ", "IV a: ", "IV a: ", "IV a：") + n4a + "\n" + AlabarderoComun.L("IV b: ", "IV b: ", "IV b: ", "IV b：") + n4b; }
    return null;
  }
}
