using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using System.Threading.Tasks;


public abstract class IAHabilidad : MonoBehaviour
{

  public String nombre;
  public GameObject vfxImpacto;
  public GameObject vfxCasteo;
  public int hAncho; //Solo para habilidades hostiles
  public int hAlcance; //En habilidades no hostiles, funciona como alcance (distancia) a la casilla del aliado
  public bool esMelee; //Aumenta el rango si esta en la columna del frente
  public bool afectaObstaculos; //Aumenta el rango si esta en la columna del frente
  [Header("Animacion")]
  [SerializeField] public bool fuerzaPoseAtaque = false;
  [SerializeField] public bool omitirAnimacionDeUso = false;
  [Header("Camara")]
  [SerializeField, Tooltip("Si esta activo, esta habilidad de IA no dispara el zoom/paneo de camara al resolverse.")]
  public bool omitirFocoCamara = false;
  [SerializeField, Range(0.15f, 2f), Tooltip("Multiplicador del foco de camara para esta habilidad de IA. 1 usa el valor global; menor es mas sutil; mayor es mas dramatico.")]
  public float intensidadFocoCamara = 1f;
  protected bool ocultarRotuloHabilidad = false;

  public int hCooldownMax;
  public int hActualCooldown;

  public GameObject Usuario;
  public Unidad scEstaUnidad;

  public bool esHostil; //Si es para enemigos o aliados
  public bool ignoraProvocacion;

  [Header("Resistencia Mágica")]
  [Tooltip("Si es true (y la habilidad es hostil), cada objetivo afectado hace UNA tirada de Resistencia Mágica por uso. Si la supera, ignora toda la aplicación (daño y efectos). Independiente del tipo de daño.")]
  public bool origenMagico = false;


  public int prioridad; //Mientras mas, mas chances que la elija

  public int costoAP;

  Casilla casillaOrigen;
  private Task secuenciaVisualEnCurso = Task.CompletedTask;
  private readonly object secuenciaVisualLock = new object();
  private bool poseJugadorAtacadoPorIAEnCurso = false;
  private const int PausaPostAproximacionMs = 150;
  protected virtual int PausaAntesVolverMs => 1400;
  private const int PausaEntreMeleesEncadenadosMs = 250;
  private const float VentanaAnimacionDuplicada = 1.1f;
  private float inicioSecuenciaVisual = -999f;
  const int PreparacionGolpeMs = 450;
  internal int MinimoEsperaAccionMs { get; private set; }
  protected virtual int DelayPreImpactoMeleeMs => MeleeTimingUtility.CalcularPreImpactoMs(scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null);
  protected virtual int DelayPostImpactoMeleeMs => MeleeTimingUtility.CalcularPostImpactoMs(scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null);
  private const float ProbabilidadPriorizarFrenteEnRango = 0.3f;

  public List<object> objPosibles = new List<object>(); //Esta variable guarda los objetivos posibles de la habilidad

  // --- Anti doble animacion de ataque -------------------------------------------------------------
  // Muchas habilidades llaman scEstaUnidad.ReproducirAnimacionAtaque() al empezar Y PrepararInicioAnimacion()
  // reproduce la pose otra vez (al llegar al objetivo). Mientras la habilidad corre desde IAUnidad, la llamada
  // manual se intercepta y se resuelve una sola vez dentro de PrepararInicioAnimacion.
  [System.NonSerialized] private bool poseAtaqueSolicitada;
  [System.NonSerialized] private bool prepararInicioLlamado;

  public void IniciarSeguimientoAnimacion()
  {
    poseAtaqueSolicitada = false;
    prepararInicioLlamado = false;
    MinimoEsperaAccionMs = 0;
  }

  // Devuelve true si la llamada manual se absorbio (se reproducira dentro de PrepararInicioAnimacion).
  public bool InterceptarAnimacionAtaqueManual()
  {
    if (omitirAnimacionDeUso)
    {
      return false;
    }

    poseAtaqueSolicitada = true;
    return true;
  }

  // Si la habilidad nunca llamo a PrepararInicioAnimacion en su tramo sincronico, se reproduce la pose pedida
  // a mano (comportamiento original) para no dejar la animacion sin hacer.
  public void ResolverAnimacionAtaqueDiferida()
  {
    if (poseAtaqueSolicitada && !prepararInicioLlamado && scEstaUnidad != null)
    {
      scEstaUnidad.ReproducirAnimacionAtaque(true);
    }
  }

  public abstract object EstablecerObjetivoPrioritario(); //Dentro de la lista objPosibles, segun la habilidad, determinar cual es la mejor opcion


  public abstract Task ActivarHabilidad();

  // Punto único de aplicación por objetivo para habilidades de IA. Comprueba la Resistencia Mágica (solo si
  // origenMagico) y, si el objetivo no resiste, resuelve los efectos con EjecutarEfectosHabilidad.
  // Una sola tirada por objetivo y por uso, sin importar cuántos efectos o daños tenga la habilidad.
  public void AplicarEfectosHabilidad(object unidad)
  {
    if ((scEstaUnidad != null && scEstaUnidad.TurnoInterrumpidoPorDerribo) || ResisteMagia(unidad)) { return; }
    EjecutarEfectosHabilidad(unidad);
  }

  // Aquí va la lógica propia de cada habilidad (antes AplicarEfectosHabilidad).
  public abstract void EjecutarEfectosHabilidad(object unidad);

  private ResistenciaMagicaUso usoResistenciaMagica;

  // Empieza un uso nuevo: las tiradas de RM de los objetivos se vuelven a hacer (lo llama IAUnidad).
  public void ReiniciarResistenciaMagica()
  {
    if (usoResistenciaMagica == null) { usoResistenciaMagica = new ResistenciaMagicaUso(); }
    usoResistenciaMagica.Reiniciar();
  }

  public bool ResisteMagia(object objeto)
  {
    if (!origenMagico || !esHostil) { return false; }

    if (scEstaUnidad == null) { scEstaUnidad = GetComponent<Unidad>(); }
    Unidad objetivo = objeto as Unidad;
    if (scEstaUnidad == null || objetivo == null) { return false; }

    if (usoResistenciaMagica == null) { usoResistenciaMagica = new ResistenciaMagicaUso(); }
    return usoResistenciaMagica.Resiste(scEstaUnidad, objetivo, nombre);
  }

  // No inferir ataques básicos de AP, cooldown, daño físico ni nombre traducido.
  public virtual bool EsIntrinsecaDuranteSilencio =>
      this is GolpeDesertor ||
      this is AtaqueArcoDesertor ||
      this is GolpeManifestacion ||
      this is GolpeMiliciano1 ||
      this is BallestaMiliciano ||
      this is EspadaCortaLadron ||
      this is IAMordidaPerroAdiestrado ||
      this is IABallestaRufian ||
      this is IAGolpeMazoRufian ||
      this is IAEspadaLargaRufian ||
      this is IAAlimaniaAcido ||
      this is IAGarraDevorador ||
      this is IAGarraGuerreroCorrompido ||
      this is IAPustulaCorrompida ||
      this is IAMordidaVagranilo ||
      this is IAMordidaVagraniloMayor ||
      this is IAGolpeAlabarda ||
      this is IAArqueroVengador ||
      this is IARayoNecrotico ||
      this is IAGolpeMazoKadryn ||
      this is AtaqueVaina ||
      this is AtaqueRaiz ||
      this is CariciadelBosque ||
      this is GolpeEspectroBosque ||
      this is GolpeFuegoFatuo ||
      this is IAGarraEspectral ||
      this is IAMordiscoArdiente ||
      this is IAGarraOsoEspectral ||
      this is IAAtaqueRaizArdiente ||
      this is GolpeEnredadera ||
      this is GarraZarkilAcechador ||
      this is IARayoZarkil ||
      this is IARayoZarkilComandante ||
      this is GarraZarkilGuerrero ||
      this is IAGarraZarkilever ||
      this is IALenguetazo ||
      this is IAMeleeEscarcha ||
      this is IAAtaqueCuervo ||
      this is IAGolpeBastonBruja ||
      this is GarraCanibalKaleTav ||
      this is IACorteHozEfigie ||
      this is IAGolpeHachaTribal ||
      this is IAMartilloLigero ||
      this is IAAtaqueLanzaTribal ||
      this is IAGarraDracoHielo ||
      this is IAGarraFaagdan ||
      this is IAPicotazoRompehielo ||
      this is GolpeFeerico ||
      this is GolpeGarroteFanatico ||
      this is IAArcoGoblin ||
      this is IAPatada ||
      this is DestruirObstaculo;

  internal bool BloqueadaPorSilencio(Unidad usuario) =>
    usuario != null && usuario.estado_silenciado > 0 && !EsIntrinsecaDuranteSilencio;

  protected bool PuedeResolverAccionIA()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = GetComponent<Unidad>();
    }

    return scEstaUnidad != null
      && !scEstaUnidad.TurnoInterrumpidoPorDerribo
      && !BloqueadaPorSilencio(scEstaUnidad)
      && scEstaUnidad.HP_actual > 0f
      && scEstaUnidad.gameObject.activeInHierarchy
      && BattleManager.Instance != null
      && BattleManager.Instance.unidadActiva == scEstaUnidad;
  }

  /// <summary>
  /// Ejecuta la animación/pose según el tipo de alcance de la habilidad IA.
  /// </summary>
  protected void ReproducirAnimacionSegunTipo(bool ignorarDuplicado = false)
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = GetComponent<Unidad>();
    }

    if (scEstaUnidad == null)
    {
      return;
    }

    AudioNPC.Animacion(this);
    if (omitirAnimacionDeUso)
    {
      return;
    }

    // poseAtaqueSolicitada: el script de la habilidad pidio la pose de ataque a mano (ReproducirAnimacionAtaque());
    // se difirio a este punto para que se reproduzca UNA sola vez y en el momento correcto (al llegar al objetivo).
    bool usarAtaque = fuerzaPoseAtaque || esMelee || poseAtaqueSolicitada;
    if (usarAtaque)
    {
      if (!ignorarDuplicado && scEstaUnidad.EsAnimacionAtaqueRecienteDesde(inicioSecuenciaVisual, VentanaAnimacionDuplicada)) { return; }
      scEstaUnidad.ReproducirAnimacionAtaque(true);
    }
    else
    {
      if (!ignorarDuplicado && scEstaUnidad.EsAnimacionHabilidadRecienteDesde(inicioSecuenciaVisual, VentanaAnimacionDuplicada)) { return; }
      scEstaUnidad.ReproducirAnimacionHabilidadNoHostil(true);
    }
  }

  public Task EsperarSecuenciaVisualAsync()
  {
    lock (secuenciaVisualLock)
    {
      return secuenciaVisualEnCurso ?? Task.CompletedTask;
    }
  }

  public virtual List<object> ListaHayObjetivosAlAlcance() //Si se devuelve vacia, es porque no hay  if (lCasillasTotal.Count == 0)
  {
    casillaOrigen = gameObject.GetComponent<Unidad>().CasillaPosicion;
    objPosibles.Clear();

    if (esHostil)//Habilidad Hostil
    {
      int alcanceReal = hAlcance;

      if (esMelee)
      {
        if (Usuario.GetComponent<Unidad>().CasillaPosicion.posX == 3)
        {
          alcanceReal += DeterminarAlcanceMeleeSegunColumnasOcupadas();
        }

        if (TieneObstaculooUnidadAdelanteDeSuLado() != 0)
        {
          alcanceReal += DeterminarAlcanceMeleeSegunColumnasOcupadas() + 1;
        }
      }

      foreach (Casilla cas in BattleManager.Instance.lCasillasTotal)
      {
        if (cas.lado != casillaOrigen.lado) //Solo incluye casillas del lado opuesto, al ser hostil
        {
          //Controles salida
          if (cas.Presente != null)
          {
            if (cas.Presente.GetComponent<Unidad>() == null && cas.Presente.GetComponent<Obstaculo>() == null)
            {  //Si la casilla no posee una unidad u obstaculo, se descarta

              continue;
            }

            if (cas.Presente.GetComponent<Obstaculo>() != null && afectaObstaculos == false) //Si no afecta obstaculos y la casilla tiene uno, la descarta
            {

              continue;
            }

            if (cas.Presente.GetComponent<Unidad>() != null) //Si la unidad esta escondida, la descarta
            {
              if (cas.Presente.GetComponent<Unidad>().ObtenerEstaEscondido() > 0 && !Usuario.GetComponent<IAUnidad>().bPuedeVerEscondidos)
              {
                continue;
              }

            }
          }
          //---
          cas.CalcularDistanciaACasilla(casillaOrigen, out int vertY, out int horX, out bool vLado);


          if (cas.Presente != null)
          {
            if (cas.Presente.GetComponent<Unidad>() != null)
            {

              if (gameObject.GetComponent<IAUnidad>().tendenciaMovY != 0)
              {


                int varYcontrol = vertY;
                if (esMelee) { varYcontrol += (varYcontrol >= 0) ? horX * 3 : -horX * 3; }

                // print("Calculo " +varYcontrol+" "+cas.Presente.GetComponent<Unidad>().uNombre);

                //  print("11 VET "+ Math.Abs(varYcontrol) + "<" +Math.Abs(gameObject.GetComponent<IAUnidad>().tendenciaMovY)+" "+cas.Presente.GetComponent<Unidad>().uNombre);

                if (Math.Abs(varYcontrol) < Math.Abs(gameObject.GetComponent<IAUnidad>().tendenciaMovY))
                {
                  gameObject.GetComponent<IAUnidad>().tendenciaMovY = vertY;

                }
              }
              else
              {
                //   print("22 VET " +gameObject.GetComponent<IAUnidad>().tendenciaMovY+" "+cas.Presente.GetComponent<Unidad>().uNombre+" estab  "+ vertY);
                gameObject.GetComponent<IAUnidad>().tendenciaMovY = vertY;
              }

            }

          }


          int distY = Math.Abs(vertY);
          int distX = Math.Abs(horX);



          if (distY > hAncho)  //No está al alcance de ancho
          {

            continue;
          }



          if (distX > alcanceReal) //No está al alcance de largo
          {
            gameObject.GetComponent<IAUnidad>().tendenciaMovX = horX; //Si la habilidad se quedó corta, se pone en tendencia por cuanto

            continue;
          }


          /* if(cas.Presente != null)
           {
             if(cas.Presente.GetComponent<Unidad>() == null ) //Si la casilla no posee una unidad, se descarta
             {  
               print("salida problema");
                continue;
             }
           }*/

      if (cas.Presente != null)
      {
        if (cas.Presente.GetComponent<Unidad>() != null)
        {
          objPosibles.Add(cas.Presente.GetComponent<Unidad>());
        }
        else if (cas.Presente.GetComponent<Obstaculo>() != null)
        {
          objPosibles.Add(cas.Presente.GetComponent<Obstaculo>());
        }
      }

    }
  }

      if (afectaObstaculos)
      {
        List<Unidad> unidadesEnAlcance = objPosibles.OfType<Unidad>().ToList();

        if (unidadesEnAlcance.Any())
        {
          // Si ya hay unidades al alcance, siempre se priorizan por sobre obstaculos.
          objPosibles.RemoveAll(x => x is Obstaculo);
        }
        else if (HayUnidadesEnemigasVivasFueraDeAlcance(unidadesEnAlcance))
        {
          // Solo permitir atacar obstaculos cuando realmente estan protegiendo unidades enemigas.
          objPosibles.RemoveAll(x => x is Obstaculo obstaculo && !ObstaculoProtegeUnidadEnemiga(obstaculo));
        }
      }

      AplicarRestriccionMeleePorInmovilizacion();
      AplicarRestriccionProvocado();
      ReordenarObjetivosHostilesDeRango();
      return objPosibles;
    }
    else
    {

      foreach (Casilla cas in BattleManager.Instance.lCasillasTotal)
      {
        if (cas.lado == casillaOrigen.lado) //Solo incluye casillas del lado popio
        {
          if (cas.Presente != null)
          {
            if ((cas.Presente.GetComponent<Unidad>() == null) || (cas.Presente == gameObject)) //Si la casilla no posee una unidad o es ella misma, se descarta
            {
              continue;
            }
          }
        }
        else { continue; }

        cas.CalcularDistanciaACasilla(casillaOrigen, out int vertY, out int horX, out bool vLado);

        int distanciaTotal = vertY + horX;
        //print(nombre+" alcance:  "+hAlcance+"  distancia: "+distanciaTotal+" ("+vertY+" + "+horX+")");
        if (hAlcance < Math.Abs(distanciaTotal))
        {

          gameObject.GetComponent<IAUnidad>().tendenciaMovX = (casillaOrigen.posX > cas.posX) ? -1 : 1;
          gameObject.GetComponent<IAUnidad>().tendenciaMovY = (casillaOrigen.posY > cas.posY) ? -1 : 1;

          continue;
        }

        if (cas.Presente != null)
        {
          if (cas.Presente.GetComponent<Unidad>() == null) //Si la casilla no posee una unidad, se descarta
          {
            continue;
          }
        }

        if (cas.Presente != null)
        {
          objPosibles.Add(cas.Presente.GetComponent<Unidad>());
        }



      }





    }
    AplicarRestriccionMeleePorInmovilizacion();
    AplicarRestriccionProvocado();
    ReordenarObjetivosHostilesDeRango();
    return objPosibles;
  }

  private void ReordenarObjetivosHostilesDeRango()
  {
    if (!esHostil || esMelee || objPosibles == null || objPosibles.Count < 2)
    {
      return;
    }

    List<Unidad> unidades = objPosibles.OfType<Unidad>().ToList();
    if (unidades.Count < 2)
    {
      return;
    }

    List<Obstaculo> obstaculos = objPosibles.OfType<Obstaculo>().ToList();
    int filaOrigen = scEstaUnidad != null && scEstaUnidad.CasillaPosicion != null ? scEstaUnidad.CasillaPosicion.posY : 0;
    bool priorizarFrente = UnityEngine.Random.value < ProbabilidadPriorizarFrenteEnRango;

    IOrderedEnumerable<Unidad> unidadesOrdenadas = priorizarFrente
      ? unidades
        .OrderByDescending(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - filaOrigen))
      : unidades
        .OrderBy(unidad => unidad.CasillaPosicion.posX)
        .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - filaOrigen));

    objPosibles.Clear();
    objPosibles.AddRange(unidadesOrdenadas.Cast<object>());
    objPosibles.AddRange(obstaculos.Cast<object>());
  }

  private void AplicarRestriccionMeleePorInmovilizacion()
  {
    if (BattleManager.Instance == null || scEstaUnidad == null)
    {
      return;
    }

    if (!BattleManager.Instance.DebeRestringirMeleePorInmovilizacion(scEstaUnidad, esMelee))
    {
      return;
    }

    objPosibles.RemoveAll(objetivo => !BattleManager.Instance.EsObjetivoMeleeAdyacentePermitido(scEstaUnidad, objetivo));
  }

  private void AplicarRestriccionProvocado()
  {
    if (BattleManager.Instance == null)
    {
      return;
    }

    if (scEstaUnidad == null)
    {
      scEstaUnidad = GetComponent<Unidad>();
    }

    if (!BattleManager.Instance.TryFiltrarObjetivosHostilesPorProvocacion(scEstaUnidad, esHostil, objPosibles, out List<object> objetivosFiltrados))
    {
      objPosibles.Clear();
      return;
    }

    if (ReferenceEquals(objPosibles, objetivosFiltrados))
    {
      return;
    }

    objPosibles.Clear();
    if (objetivosFiltrados != null && objetivosFiltrados.Count > 0)
    {
      objPosibles.AddRange(objetivosFiltrados);
    }
  }

  private bool HayUnidadesEnemigasVivasFueraDeAlcance(List<Unidad> unidadesEnAlcance)
  {
    if (BattleManager.Instance == null || BattleManager.Instance.lUnidadesTotal == null || casillaOrigen == null)
    {
      return false;
    }

    HashSet<Unidad> enAlcanceSet = new HashSet<Unidad>(unidadesEnAlcance ?? new List<Unidad>());
    foreach (Unidad unidad in BattleManager.Instance.lUnidadesTotal)
    {
      if (!EsUnidadEnemigaVisible(unidad))
      {
        continue;
      }

      if (!enAlcanceSet.Contains(unidad))
      {
        return true;
      }
    }

    return false;
  }

  private bool ObstaculoProtegeUnidadEnemiga(Obstaculo obstaculo)
  {
    if (obstaculo == null || obstaculo.CasillaPosicion == null || casillaOrigen == null || BattleManager.Instance == null)
    {
      return false;
    }

    Casilla casillaObstaculo = obstaculo.CasillaPosicion;
    if (casillaObstaculo.lado == casillaOrigen.lado)
    {
      return false;
    }

    foreach (Unidad unidad in BattleManager.Instance.lUnidadesTotal)
    {
      if (!EsUnidadEnemigaVisible(unidad))
      {
        continue;
      }

      Casilla casillaUnidad = unidad.CasillaPosicion;
      if (casillaUnidad == null || casillaUnidad.lado != casillaObstaculo.lado)
      {
        continue;
      }

      bool estaDetras = casillaUnidad.posX < casillaObstaculo.posX;
      bool enCoberturaLateral = Math.Abs(casillaUnidad.posY - casillaObstaculo.posY) <= hAncho;
      if (estaDetras && enCoberturaLateral)
      {
        return true;
      }
    }

    return false;
  }

  private bool EsUnidadEnemigaVisible(Unidad unidad)
  {
    if (unidad == null || unidad.HP_actual <= 0 || unidad.CasillaPosicion == null || casillaOrigen == null)
    {
      return false;
    }

    if (unidad.CasillaPosicion.lado == casillaOrigen.lado)
    {
      return false;
    }

    IAUnidad ia = Usuario != null ? Usuario.GetComponent<IAUnidad>() : null;
    if (ia != null && !ia.bPuedeVerEscondidos && unidad.ObtenerEstaEscondido() > 0)
    {
      return false;
    }

    return true;
  }

  int DeterminarAlcanceMeleeSegunColumnasOcupadas()
  {
    LadoManager scLado = casillaOrigen.ladoOpuesto.GetComponent<LadoManager>();

    int posYorigen = scEstaUnidad.CasillaPosicion.posY;


    List<Casilla> casillasAdyacentesyFrenteColumna1 = new List<Casilla>();
    List<Casilla> casillasAdyacentesyFrenteColumna2 = new List<Casilla>();

    foreach (Transform child in casillaOrigen.ladoOpuesto.transform) //Itera en cada casilla del lado opuesto
    {
      Casilla cas = child.GetComponent<Casilla>();

      if (cas.posX == 3) //Columna 1 (frente)
      {
        int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal

        if (calculo < 2)
        {
          casillasAdyacentesyFrenteColumna1.Add(cas);
        }
      }

      if (cas.posX == 2) //Columna 2 (medio)
      {
        int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal

        if (calculo < 2)
        {
          casillasAdyacentesyFrenteColumna2.Add(cas);
        }
      }


    }

    //Se fija si las 3 casillas de la columna 1 están vacias
    foreach (Casilla cas in casillasAdyacentesyFrenteColumna1)
    {
      if (cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad)) //si alguna de las 3 tiene algo, no aumenta el rango melee
      {
        return 0;
      }
    }





    foreach (Casilla cas in casillasAdyacentesyFrenteColumna2)
    {
      if (cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad)) //y si alguna de las 3 tiene algo, aumenta solo en 1 
      {
        return 1;
      }
    }


    return 2; //si ninguna de las 2 columnas tiene algo, aumenta al maximo
  }

  //Ataque vs Defensa convencional
  public int TiradaAtaque(float defensaObjetivo, float atributoAtaca, float modificadorHabilidadaAtaque, float modificadorDadoCritico, Unidad unidadAtacada, float tiradaAtaque = -1, int rangoPifiaExtra = 0)
  {
   //Pifia = -1
    //Fallo = 0
    //Roce = 1
    //Golpe = 2
    //Crítico = 3
    //Si la habilidad es hostil, no Discreta, y tiene Escondido tier 1, se revela
    
    Unidad objetivoProyectil = unidadAtacada;

    if (scEstaUnidad.ObtenerEstaEscondido() > 0)
    {
      scEstaUnidad.PerderEscondido();
    }

    bool objetivoUnitario = esMelee && unidadAtacada != null;
    if (unidadAtacada != null)
    {
      ReaccionRiposte.TryPrepararIntercepcion(scEstaUnidad, unidadAtacada, esMelee, objetivoUnitario, out Unidad objetivoIntercepcion, out float defensaIntercepcion);
      unidadAtacada = objetivoIntercepcion;
      defensaObjetivo = defensaIntercepcion;
      ActivarPoseJugadorAtacadoPorIATemporal(unidadAtacada);
      EstadoReliquia.ReaccionJuramento(scEstaUnidad, unidadAtacada);
    }

    int resultado = 0;
    float iTiradaAtaque = 0;
    float tiradaBase = tiradaAtaque;
    
    if (tiradaAtaque == -1)
    {
      iTiradaAtaque = SuerteCombate.TirarD20(scEstaUnidad);
      tiradaBase = iTiradaAtaque;
    }
    else { iTiradaAtaque = tiradaAtaque; }
    float modAtaque = scEstaUnidad != null ? scEstaUnidad.ObtenerModificadorAtaqueIA() : 0f;
    float iResultadoAtaque = iTiradaAtaque + atributoAtaca + modificadorHabilidadaAtaque + modAtaque;

    string objetivoNombre = unidadAtacada != null ? unidadAtacada.uNombre : TRADU.i.Traducir("objetivo");
    CampaignManager campaignTraits = CampaignManager.Instance;
    AdministradorEscenas adminTraits = campaignTraits != null ? campaignTraits.scAdministradorEscenas : null;
    Personaje personajeTraits = adminTraits != null ? adminTraits.ObtenerPersonajeAliadoSeleccionadoPorUnidad(scEstaUnidad) : null;
    int extraPifiaTraits = personajeTraits != null && personajeTraits.TieneRasgo(PersonajeTraitCatalog.TraitTorpe) ? 1 : 0;
    bool noPuedePifiar = personajeTraits != null && personajeTraits.TieneRasgo(PersonajeTraitCatalog.TraitCoordinado);
    float limitePifia = noPuedePifiar ? 1f : 2 + rangoPifiaExtra + extraPifiaTraits;
    int umbralPifia = Mathf.RoundToInt(limitePifia - 1);
    float umbralCritico = 19 - modificadorDadoCritico;
    string textoResultado;
    CombatLogFormatter.CombatOutcome outcome;

    if (iTiradaAtaque < limitePifia)//Pifia
    {
      Unidad unidadTextoPifia = unidadAtacada != null ? unidadAtacada : scEstaUnidad;
      unidadTextoPifia?.GenerarTextoFlotante(TRADU.i.Traducir("Pifia"), Color.red, FloatingTextContext.Miss);
      scEstaUnidad?.ReproducirFlashPifiaLeveRapido();
      textoResultado = TRADU.i.Traducir("Pifia");
      BattleManager.Instance.EscribirLog(
        CombatLogFormatter.FormatearAtaque(
          scEstaUnidad.uNombre,
          objetivoNombre,
          tiradaBase,
          iTiradaAtaque,
          atributoAtaca,
          modificadorHabilidadaAtaque,
          modAtaque,
          defensaObjetivo,
          textoResultado,
          CombatLogFormatter.CombatOutcome.Pifia,
          umbralPifia,
          Mathf.RoundToInt(umbralCritico)));
      if (esMelee)
      {
        Vector3 pos = scEstaUnidad != null ? scEstaUnidad.transform.position : transform.position;
        AjustesAudio.ReproducirClipEnPunto(BattleManager.Instance.contenedorPrefabs.sonidoErrar, pos);
      }
      unidadAtacada?.NotificarAtaqueRecibido();
      BanterBattleDirector.NotificarResultadoAtaque(scEstaUnidad, unidadAtacada, -1);
      ArrowFlight.NotificarResultadoAtaque(scEstaUnidad, objetivoProyectil, -1);

      return -1;
    }

    if (iTiradaAtaque >= umbralCritico)
    {
      textoResultado = TRADU.i.Traducir("Crítico");
      ScreenFlash.FlashCritical();
      BattleManager.Instance.EscribirLog(
        CombatLogFormatter.FormatearAtaque(
          scEstaUnidad.uNombre,
          objetivoNombre,
          tiradaBase,
          iTiradaAtaque,
          atributoAtaca,
          modificadorHabilidadaAtaque,
          modAtaque,
          defensaObjetivo,
          textoResultado,
          CombatLogFormatter.CombatOutcome.Critico,
          umbralPifia,
          Mathf.RoundToInt(umbralCritico),
          0f,
          TRADU.i.Traducir("Impacto crítico")));
      unidadAtacada?.NotificarAtaqueRecibido();
      BanterBattleDirector.NotificarResultadoAtaque(scEstaUnidad, unidadAtacada, 3);
      AudioNPC.Impacto(scEstaUnidad, 3);
      ArrowFlight.NotificarResultadoAtaque(scEstaUnidad, objetivoProyectil, 3);
      return 3; //Golpe crítico
    }



    if (iResultadoAtaque > defensaObjetivo)
    {
      resultado = 2; //Golpe
      outcome = CombatLogFormatter.CombatOutcome.Golpe;
      textoResultado = TRADU.i.Traducir("Golpe");
    }
    else if (Mathf.Approximately(iResultadoAtaque, defensaObjetivo))
    {
      resultado = 1; //Roce
      outcome = CombatLogFormatter.CombatOutcome.Roce;
      textoResultado = TRADU.i.Traducir("Roce");
    }
    else
    {
      resultado = 0; //Fallo
      outcome = CombatLogFormatter.CombatOutcome.Fallo;
      textoResultado = TRADU.i.Traducir("Fallo");
      unidadAtacada.GenerarTextoFlotante(TRADU.i.Traducir("Fallo"), Color.grey, FloatingTextContext.Miss);
    }

    BattleManager.Instance.EscribirLog(
      CombatLogFormatter.FormatearAtaque(
        scEstaUnidad.uNombre,
        objetivoNombre,
        tiradaBase,
        iTiradaAtaque,
        atributoAtaca,
        modificadorHabilidadaAtaque,
        modAtaque,
        defensaObjetivo,
        textoResultado,
        outcome,
        umbralPifia,
        Mathf.RoundToInt(umbralCritico)));



    if (resultado < 2 && esMelee)
    {
      Vector3 pos = scEstaUnidad != null ? scEstaUnidad.transform.position : transform.position;
      AjustesAudio.ReproducirClipEnPunto(BattleManager.Instance.contenedorPrefabs.sonidoErrar, pos);
    }

    unidadAtacada?.NotificarAtaqueRecibido();
    AudioNPC.Impacto(scEstaUnidad, resultado);
    ArrowFlight.NotificarResultadoAtaque(scEstaUnidad, objetivoProyectil, resultado);
    return resultado;
  }

  void ActivarPoseJugadorAtacadoPorIATemporal(Unidad unidadAtacada)
  {
    if (poseJugadorAtacadoPorIAEnCurso)
    {
      return;
    }

    UnidadPoseController poseObjetivo = ObtenerPoseJugadorAtacadoPorIA(unidadAtacada);
    if (poseObjetivo != null)
    {
      poseObjetivo.PlayPoseObjetivoHostilTemporal(0.6f);
    }
  }

  UnidadPoseController IniciarPoseJugadorAtacadoPorIA(object objetivo)
  {
    UnidadPoseController poseObjetivo = ObtenerPoseJugadorAtacadoPorIA(objetivo as Unidad);
    if (poseObjetivo == null)
    {
      return null;
    }

    poseJugadorAtacadoPorIAEnCurso = true;
    poseObjetivo.EnterPoseObjetivoHostil();
    return poseObjetivo;
  }

  void FinalizarPoseJugadorAtacadoPorIA(UnidadPoseController poseObjetivo)
  {
    if (poseObjetivo == null)
    {
      return;
    }

    poseObjetivo.ExitPoseObjetivoHostil();
    poseJugadorAtacadoPorIAEnCurso = false;
  }

  UnidadPoseController ObtenerPoseJugadorAtacadoPorIA(Unidad unidadAtacada)
  {
    if (!esHostil || scEstaUnidad == null || unidadAtacada == null)
    {
      return null;
    }

    if (scEstaUnidad.GetComponent<IAUnidad>() == null || unidadAtacada.GetComponent<IAUnidad>() != null)
    {
      return null;
    }

    if (scEstaUnidad.CasillaPosicion == null || unidadAtacada.CasillaPosicion == null)
    {
      return null;
    }

    if (scEstaUnidad.CasillaPosicion.lado == unidadAtacada.CasillaPosicion.lado)
    {
      return null;
    }

    UnidadPoseController poseObjetivo = unidadAtacada.GetComponent<UnidadPoseController>();
    if (poseObjetivo == null || poseObjetivo.poseTurnoActivo == null)
    {
      return null;
    }

    return poseObjetivo;
  }

  //Tiradas Salvacion vs Atributo 
  /*
  public bool TiradaSalvacion(float atributoDefiende, float atributoAtaca, float modificadorHabilidadaAtaque)
  {
    bool resultado = false;

    float iTiradaAtaque = UnityEngine.Random.Range(1,21);
    float iTiradaDefensa = UnityEngine.Random.Range(1,21);

    float iResultadoAtaque = iTiradaAtaque + atributoAtaca + modificadorHabilidadaAtaque;
    float iResultadoDefensa = iTiradaDefensa + atributoDefiende;


    resultado = iResultadoAtaque > iResultadoDefensa;

    return resultado;
  }*/

  int TieneObstaculooUnidadAdelanteDeSuLado()
  {
    int orX = casillaOrigen.posX;
    int orY = casillaOrigen.posY;
    GameObject lado = casillaOrigen.ladoGO;


    if (orX != 2) //solamente relevante en la columna del medio
    {
      return 0;
    }

    Casilla casillaRevisar = null;
    foreach (Transform child in lado.transform)
    {
      Casilla cas = child.GetComponent<Casilla>();
      if ((cas.posY == orY) && (cas.posX == orX + 1))
      {
        casillaRevisar = cas;
      }

    }

    if (casillaRevisar.Presente != null)
    {
      if (casillaRevisar.Presente.GetComponent<Unidad>() != null)
      {
        return 1; //Devuelve 1 si es unidad
      }

      if (casillaRevisar.Presente.GetComponent<Obstaculo>() != null)
      {
        if (casillaRevisar.Presente.GetComponent<Obstaculo>().bPermiteAtacarDetras)
        {
          return 2; //Devuelve 2 si es obstaculo
        }
        else { return 0; }
      }
    }
    return 0; //Devuelve 0 si no hay nada 
  }
protected List<object> unidadesNoParticipantes; // Lo almacenamos por si hace falta desombrear después

  // Un único reloj para el gesto y su efecto. Esperar el retorno sigue siendo
  // responsabilidad de la secuencia visual, también cuando se encadenan ataques.
  protected async Task GolpearAlLlegarAsync(object objetivo, string clip, Action alLlegar = null,
    List<object> zona = null, Action efectoEnZona = null)
  {
    // Ida, asentamiento, preparación y posible pausa de la habilidad tras el golpe.
    MinimoEsperaAccionMs = this is IAPicotazoRompehielo ? 4200 : 2400;
    var aplicado = new TaskCompletionSource<bool>();
    PrepararInicioAnimacion(zona, objetivo, () =>
    {
      try
      {
        AplicarEfectosHabilidad(objetivo);
        efectoEnZona?.Invoke();
        aplicado.TrySetResult(true);
      }
      catch (Exception ex) { aplicado.TrySetException(ex); }
      return Task.CompletedTask;
    }, clip, alLlegar);
    // La muerte, el derribo o el cambio de turno pueden cancelar antes del impacto.
    await Task.WhenAny(aplicado.Task, EsperarSecuenciaVisualAsync());
    if (aplicado.Task.IsCompleted) await aplicado.Task;
  }

  protected async void PrepararInicioAnimacion(List<object> objetivos, object solo, Func<Task> resolverImpacto = null,
    string clipAlLlegar = null, Action alLlegar = null)
  {
    prepararInicioLlamado = true;
    SecuenciaNPC secuenciaGolpe = null;
    int tokenGolpe = 0;
    TaskCompletionSource<bool> visualTcs = new TaskCompletionSource<bool>();
    bool focoCamaraAplicado = false;
    bool mantenerFocoCamaraPorCadena = false;
    UnidadPoseController poseObjetivoAtacado = null;
    lock (secuenciaVisualLock)
    {
      secuenciaVisualEnCurso = visualTcs.Task;
    }

    try
    {
      if (!PuedeResolverAccionIA())
      {
        return;
      }

      inicioSecuenciaVisual = Time.time;
      if (scEstaUnidad == null)
      {
        scEstaUnidad = GetComponent<Unidad>();
      }

      if (scEstaUnidad != null)
      {
        scEstaUnidad.SetSuprimirAnimacionIA(true);
      }

      if (!omitirFocoCamara && BattleManager.Instance != null)
      {
        List<object> objetivosCamara = new List<object>();
        if (objetivos != null)
        {
          objetivosCamara.AddRange(objetivos);
        }
        if (solo != null)
        {
          objetivosCamara.Add(solo);
        }

        bool focoEsArea = hAncho > 1 || objetivosCamara.Count > 1;
        BattleManager.Instance.EnfocarCamaraHabilidad(scEstaUnidad, objetivosCamara, esHostil, true, intensidadFocoCamara, esMelee, focoEsArea);
        focoCamaraAplicado = true;
      }

      if (!esMelee)
      {
        await ForzarRetornoMeleeVisualAsync();
      }

      // Log de uso de habilidad de IA
      string nombreHab = TRADU.i != null ? TRADU.i.Traducir(nombre) : nombre;
      if (BattleManager.Instance != null && scEstaUnidad != null)
      {
        string unidadNombre = TRADU.i != null ? TRADU.i.Traducir(scEstaUnidad.uNombre) : scEstaUnidad.uNombre;
        string verboUsa = TRADU.i != null ? TRADU.i.Traducir("usa ") : "usa ";
        BattleManager.Instance.EscribirLog(unidadNombre + " " + verboUsa + nombreHab + ".");
      }
    unidadesNoParticipantes = new List<object>(BattleManager.Instance.lUnidadesTotal);
    unidadesNoParticipantes.Remove(scEstaUnidad);

    if (!ocultarRotuloHabilidad)
    {
      scEstaUnidad.MostrarRotuloHabilidadIA(nombreHab, new Color(1f, 0.86f, 0.62f, 1f));
    }

    if (objetivos != null && objetivos.Count > 0)
    {

      foreach (var objetivo in objetivos)
      {
        unidadesNoParticipantes.Remove(objetivo);
      }
    }

    if (solo != null)
    {
      unidadesNoParticipantes.Remove(solo);
    }

    List<Obstaculo> obstaculosObjetivos = new List<Obstaculo>();
    if (objetivos != null && objetivos.Count > 0)
    {
      obstaculosObjetivos.AddRange(objetivos.FindAll(x => x is Obstaculo).ConvertAll(x => (Obstaculo)x));
    }
    if (solo is Obstaculo obstaculoSolo)
    {
      obstaculosObjetivos.Add(obstaculoSolo);
    }
    foreach (GameObject obstaculoGO in GameObject.FindGameObjectsWithTag("Obstaculo"))
    {
      Obstaculo obstaculo = obstaculoGO.GetComponent<Obstaculo>();
      if (obstaculo == null)
      {
        continue;
      }
      if (!obstaculosObjetivos.Contains(obstaculo))
      {
        unidadesNoParticipantes.Add(obstaculo);
      }
    }

    BattleManager.Instance.SombrearANoParticipantesHabilidad(unidadesNoParticipantes);

    // Aproximación visual si es melee; usa primer objetivo o "solo"
    bool mantenerAdelantePorCadena = DebeMantenerAdelanteParaEncadenarMelee();
    mantenerFocoCamaraPorCadena = focoCamaraAplicado && mantenerAdelantePorCadena;
    object objetivoVisual = solo ?? (objetivos != null && objetivos.Count > 0 ? objetivos[0] : null);
    poseObjetivoAtacado = esMelee ? IniciarPoseJugadorAtacadoPorIA(objetivoVisual) : null;
    bool seAproximo = await IntentarAproximarVisualMeleeAsync(objetivoVisual, mantenerAdelantePorCadena);
    await EsperarPostAproximacionMeleeAsync(seAproximo);

    if (PuedeResolverAccionIA())
    {
      ReproducirAnimacionSegunTipo(true);
      if (clipAlLlegar != null)
      {
        secuenciaGolpe = SecuenciaNPC.De(scEstaUnidad);
        tokenGolpe = secuenciaGolpe?.PrepararContacto(clipAlLlegar, PreparacionGolpeMs * .001f) ?? 0;
        try { alLlegar?.Invoke(); }
        catch (Exception ex) { Debug.LogException(ex); }
      }
      // Las habilidades que ya esperaban la llegada conservan el tiempo de su perfil.
      string clipPerfil = this switch
      {
        IAMordidaVagranilo _ => "Mordida",
        IAGolpeAlabarda _ => "Estocada",
        IAGolpeMazoKadryn _ => "Mazo",
        GolpeGarroteFanatico _ => "Mazo",
        EspadaSilenciadorKadryn _ => "Golpe",
        IAMordiscoArdiente _ => "Mordida",
        IAGarraIgnea _ => "Garra",
        IAGarraEspectral _ => "Garra",
        IAGarraOsoEspectral _ => "Garra",
        GolpeEnredadera _ => "Enredadera",
        IAAullidoGelido _ => "Garra",
        IAAbrazoInvierno _ => "Abrazo",
        IARoceGelido _ => "Roce",
        GarraCanibalKaleTav _ => "Garra",
        IACorteHozEfigie _ => "Corte",
        IAAtaqueLanzaTribal _ => "Estocada",
        IAGarraDracoHielo _ => "Garra",
        IADevorarSangre _ => "Devorar",
        IAGarraDevorador _ => "Garra",
        EspadaCortaLadron _ => "Corte",
        IAEspadaLargaRufian _ => "Tajo",
        _ => null
      };
      if (clipPerfil != null)
      {
        secuenciaGolpe = SecuenciaNPC.De(scEstaUnidad);
        if (resolverImpacto != null && esMelee && DelayPreImpactoMeleeMs > 0)
          tokenGolpe = secuenciaGolpe?.PrepararContacto(clipPerfil, DelayPreImpactoMeleeMs * .001f) ?? 0;
        else
          secuenciaGolpe?.Lanzar(clipPerfil, DelayPreImpactoMeleeMs * .001f);
      }
      if (this is IAMordidaVagranilo || this is IAMordidaVagraniloMayor)
        secuenciaGolpe?.ApuntarMordidaVagranilo(objetivoVisual as Component);
      if (this is IALanzamientoDagaRufian) SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Daga", .185f);
    }

    // La supresion solo se necesita durante la preparacion visual del ataque actual.
    // Si se mantiene activa hasta el final de toda la secuencia, puede desincronizar
    // la pose/animacion del siguiente ataque encadenado.
    if (scEstaUnidad != null)
    {
      scEstaUnidad.SetSuprimirAnimacionIA(false);
    }

    if (resolverImpacto != null)
    {
      int espera = clipAlLlegar != null ? PreparacionGolpeMs : esMelee ? DelayPreImpactoMeleeMs : 0;
      if (espera > 0)
      {
        await BattleManager.DelayCombateAsync(espera);
      }

      if (PuedeResolverAccionIA())
      {
        secuenciaGolpe?.ResolverContacto(tokenGolpe, true);
        await resolverImpacto();
      }

      if (clipAlLlegar == null && esMelee && DelayPostImpactoMeleeMs > 0)
      {
        await BattleManager.DelayCombateAsync(DelayPostImpactoMeleeMs);
      }
    }

    if (mantenerAdelantePorCadena && (scEstaUnidad == null || scEstaUnidad.ObtenerAPActual() <= 0))
    {
      mantenerAdelantePorCadena = false;
      mantenerFocoCamaraPorCadena = false;
    }

    if (mantenerAdelantePorCadena)
    {
      if (PausaEntreMeleesEncadenadosMs > 0)
      {
        await BattleManager.DelayCombateAsync(PausaEntreMeleesEncadenadosMs);
      }
    }
    else if (PausaAntesVolverMs > 0 && (scEstaUnidad == null || !scEstaUnidad.TurnoInterrumpidoPorDerribo))
    {
      // En las rutas de 450 ms la preparación ya formaba parte de esta pausa.
      int restante = PausaAntesVolverMs - (clipAlLlegar != null ? PreparacionGolpeMs : 0);
      if (restante > 0) await BattleManager.DelayCombateAsync(restante);
    }
    await VolverTrasAproximacionVisualAsync(seAproximo, !mantenerAdelantePorCadena);

      BattleManager.Instance.DesombrearANoParticipantesHabilidad(unidadesNoParticipantes);
    }
    catch (Exception ex)
    {
      Debug.LogWarning($"[IAHabilidad] Error en PrepararInicioAnimacion: {ex.Message}");
    }
    finally
    {
      secuenciaGolpe?.ResolverContacto(tokenGolpe, false);
      FinalizarPoseJugadorAtacadoPorIA(poseObjetivoAtacado);

      if (scEstaUnidad != null)
      {
        scEstaUnidad.SetSuprimirAnimacionIA(false);
      }

      if (focoCamaraAplicado && !mantenerFocoCamaraPorCadena && BattleManager.Instance != null)
      {
        BattleManager.Instance.RestaurarCamaraHabilidad();
      }

      visualTcs.TrySetResult(true);
    }
}

  protected Task PrepararInicioAnimacionConImpactoAsync(object objetivo)
  {
    return PrepararInicioAnimacionConImpactoAsync(null, objetivo, () =>
    {
      AplicarEfectosHabilidad(objetivo);
      return Task.CompletedTask;
    });
  }

  protected async Task PrepararInicioAnimacionConImpactoAsync(List<object> objetivos, object solo, Func<Task> resolverImpacto)
  {
    PrepararInicioAnimacion(objetivos, solo, resolverImpacto);
    await EsperarSecuenciaVisualAsync();
  }

  // Aproximacion visual leve (opt-in): una unidad grande con ataque de area puede adelantarse un poco.
  // Fraccion del camino hacia el objetivo (0 = desactivada) y tope en unidades de mundo.
  protected virtual float AproximacionLeveFraccion => 0f;
  protected virtual float AproximacionLeveMaxima => 0f;

  protected Task<bool> IntentarAproximarVisualMeleeAsync(object objetivo, bool mantenerAdelante = false)
  {
    MeleeApproachMover mover = MeleeApproachMover.ObtenerOCrear(scEstaUnidad);
    if (mover == null)
    {
      return Task.FromResult(false);
    }

    if (esMelee && AproximacionLeveFraccion > 0f)
    {
      return mover.PrepararAproximacionLeveIAAsync(objetivo, AproximacionLeveFraccion, AproximacionLeveMaxima, mantenerAdelante);
    }

    return mover.PrepararAproximacionIAAsync(esMelee, hAncho, objetivo, mantenerAdelante);
  }

  protected Task VolverTrasAproximacionVisualAsync(bool seAproximo, bool forzar = false)
  {
    MeleeApproachMover mover = MeleeApproachMover.ObtenerOCrear(scEstaUnidad);
    if (!seAproximo || mover == null)
    {
      return Task.CompletedTask;
    }

    return mover.VolverAPosicionInicialAsync(forzar);
  }

  protected Task ForzarRetornoMeleeVisualAsync()
  {
    if (scEstaUnidad == null)
    {
      return Task.CompletedTask;
    }

    MeleeApproachMover mover = scEstaUnidad.GetComponent<MeleeApproachMover>();
    return mover != null ? mover.VolverAPosicionInicialAsync(true) : Task.CompletedTask;
  }

  protected Task EsperarPostAproximacionMeleeAsync(bool seAproximo)
  {
    if (!seAproximo || PausaPostAproximacionMs <= 0)
    {
      return Task.CompletedTask;
    }

    return BattleManager.DelayCombateAsync(PausaPostAproximacionMs);
  }

  /// <summary>
  /// Ejecuta la habilidad con aproximación visual si es melee. Reduce boilerplate en las IA melee.
  /// </summary>
  protected async Task EjecutarMeleeConAproximacionAsync(object objetivo, Func<Task> resolver, bool mantenerAdelante = false, bool forzarRetornoDespues = true)
  {
    bool mantenerReal = mantenerAdelante || DebeMantenerAdelanteParaEncadenarMelee();
    UnidadPoseController poseObjetivoAtacado = IniciarPoseJugadorAtacadoPorIA(objetivo);
    bool seAproximo = false;
    bool poseAtaqueSostenidaActiva = false;

    try
    {
      seAproximo = await IntentarAproximarVisualMeleeAsync(objetivo, mantenerReal);
      await EsperarPostAproximacionMeleeAsync(seAproximo);

      if (scEstaUnidad != null)
      {
        scEstaUnidad.IniciarPoseAtaqueSostenida(true);
        poseAtaqueSostenidaActiva = true;
      }

      if (DelayPreImpactoMeleeMs > 0)
      {
        await BattleManager.DelayCombateAsync(DelayPreImpactoMeleeMs);
      }

      if (resolver != null && PuedeResolverAccionIA())
      {
        await resolver();
      }

      if (DelayPostImpactoMeleeMs > 0)
      {
        await BattleManager.DelayCombateAsync(DelayPostImpactoMeleeMs);
      }
    }
    finally
    {
      bool mantenerRealVigente = mantenerReal && scEstaUnidad != null && scEstaUnidad.ObtenerAPActual() > 0;
      bool debeForzarRetorno = !mantenerRealVigente && forzarRetornoDespues;
      await VolverTrasAproximacionVisualAsync(seAproximo, debeForzarRetorno);

      if (poseAtaqueSostenidaActiva && !seAproximo && scEstaUnidad != null)
      {
        scEstaUnidad.FinalizarPoseAtaqueSostenida();
      }

      FinalizarPoseJugadorAtacadoPorIA(poseObjetivoAtacado);
    }
  }

  protected bool DebeMantenerAdelanteParaEncadenarMelee()
  {
    if (scEstaUnidad == null || !esMelee || hAncho > 1)
    {
      return false;
    }

    float apDisponiblePost = scEstaUnidad.ObtenerAPActual();
    if (apDisponiblePost <= 0)
    {
      return false;
    }

    if (TieneOtraHabilidadMeleeDisponible(apDisponiblePost, true))
    {
      return true;
    }

    return scEstaUnidad.GetComponent<IAUnidad>() != null;
  }

  protected bool TieneOtraHabilidadMeleeDisponible(float apDisponiblePost, bool incluirEsta = true)
  {
    if (scEstaUnidad == null)
    {
      return false;
    }

    IAHabilidad[] habilidades = scEstaUnidad.GetComponents<IAHabilidad>();
    foreach (var hab in habilidades)
    {
      if (hab == null) continue;
      if (!incluirEsta && hab == this) continue;
      if (!hab.esMelee) continue;
      if (hab.hAncho > 1) continue;
      if (hab.hActualCooldown > 0) continue;
      // Mantiene el mismo criterio de disponibilidad que usa IAUnidad.HayHabilidadesPosibles (permite AP + 1).
      if ((apDisponiblePost + 1f) < hab.costoAP) continue;
      return true;
    }
    return false;
  }



}



