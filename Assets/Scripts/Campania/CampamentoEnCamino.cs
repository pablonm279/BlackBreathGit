using System;
using System.Collections.Generic;
using UnityEngine;

public enum EstadoCampamentoEnCamino
{
  Inactivo,      // No hay encuentro.
  Eligiendo,     // Encuentro generado, el jugador todavia no eligio accion.
  DefensaEnCurso,// "Advertirles del peligro" eligio: la defensa de caravana esta abierta o por resolverse.
  Resuelto       // Ya se resolvio (UltimoResultado). No admite mas acciones.
}

public enum AccionCampamentoEnCamino
{
  Ninguna,
  Sobornar,
  Advertir,
  Forzar,
  Irse
}

// Resultado de una accion o del cierre de la defensa. Es una foto: sigue siendo valido aunque el protector se haya descartado.
public class ResultadoCampamentoEnCamino
{
  public AccionCampamentoEnCamino accion;

  // false: la accion se rechazo y no se consumio nada (ver motivoRechazo).
  public bool ejecutada;
  // Claves estables: "sin_encuentro", "defensa_en_curso", "oro_insuficiente", "batalla_no_disponible".
  public string motivoRechazo = "";

  // Advertir: true cuando la defensa quedo abierta. El resultado final llega despues por AlResolverse / UltimoResultado.
  public bool defensaIniciada;
  public bool huboCombate;
  public bool victoria;
  // Advertir + derrota: el encuentro completo se pierde, ni el sequito ni el protector se unen.
  public bool encuentroPerdido;

  public int sequitoId;
  public string nombreSequito = "";
  public bool sequitoIncorporado;
  public bool sequitoYaEstabaPresente;

  public string nombreProtector = "";
  public int idClaseProtector;
  public string nombreClaseProtector = "";
  public int nivelProtector;
  public bool protectorIncorporado;
  // true: el protector tenia que unirse pero no habia plaza al resolver.
  public bool protectorSinPlaza;

  public int oroGastado;
  public int esperanzaPerdida;
  public float horasConsumidas;
}

// Logica del nodo "Campamento en el Camino" (nodo tipo 7). Una instancia vive en CampaignManager.campamentoEnCamino.
// El panel solo lee propiedades y llama a Sobornar / Advertir / Forzar; no decide reglas.
public class CampamentoEnCamino
{
  public const int CostoSoborno = 500;
  public const float HorasAdvertir = 5f;
  public const int EsperanzaForzar = 20;

  const int PrimerSequitoSorteable = 4;
  const int UltimoSequitoSorteable = 11;
  const int PrimeraClase = 1;
  const int UltimaClase = 7; // 7 = Alabardero
  const int NivelMaximoProtector = 3;

  // Se emite cuando cambia cualquier dato del encuentro (se genero, se resolvio, se reinicio).
  public event Action AlCambiar;
  // Se emite una sola vez por encuentro, con el resultado final.
  public event Action<ResultadoCampamentoEnCamino> AlResolverse;

  public EstadoCampamentoEnCamino Estado { get; private set; }
  public ResultadoCampamentoEnCamino UltimoResultado { get; private set; }
  List<string> diferenciasEsperaBitacora;

  // Faccion atacante sorteada al elegir "Advertirles del peligro".
  public string FaccionAtacanteId { get; private set; } = "";
  public string FaccionAtacanteNombre { get; private set; } = "";

  public int SequitoId { get; private set; }
  // Protector completo (estadisticas, habilidades, equipo). Es null cuando ya fue descartado; usar las copias de abajo para mostrar.
  public Personaje Protector { get; private set; }
  public string NombreProtector { get; private set; } = "";
  public int IdClaseProtector { get; private set; }
  public int NivelProtector { get; private set; }
  public Sprite RetratoProtector { get; private set; }

  public bool Pendiente { get { return Estado == EstadoCampamentoEnCamino.Eligiendo || Estado == EstadoCampamentoEnCamino.DefensaEnCurso; } }
  public bool DefensaEnCurso { get { return Estado == EstadoCampamentoEnCamino.DefensaEnCurso; } }
  // true mientras pasan las horas de "Advertirles" y la defensa todavia no se abrio.
  public bool EsperandoDefensa { get; private set; }

  // ------------------------------------------------------------------ Datos para el panel
  public string NombreSequito { get { return ObtenerNombreSequito(SequitoId); } }
  public string NombreClaseProtector { get { return ObtenerNombreClase(IdClaseProtector); } }
  // El sorteo evita los sequitos que la caravana ya tiene; solo es true si ya los tenia todos.
  public bool SequitoYaPresente { get { return Campania != null && Campania.scMenuSequito != null && Campania.scMenuSequito.TieneSequito(SequitoId); } }

  public int OroActual { get { return Campania != null ? Campania.GetOroActuales() : 0; } }
  public bool OroSuficiente { get { return OroActual >= CostoSoborno; } }
  // Consultar antes de elegir: si es false el panel muestra "No hay espacio suficiente" y ajusta la descripcion de Sobornar.
  public bool HayPlazaParaProtector { get { return Campania != null && Campania.TieneCapacidadDisponibleParaHeroe(); } }
  public bool ForzarPuedeVaciarEsperanza { get { return Campania != null && Campania.GetEsperanzaActual() <= EsperanzaForzar; } }

  public bool PuedeSobornar { get { return Estado == EstadoCampamentoEnCamino.Eligiendo && OroSuficiente; } }
  public bool PuedeAdvertir { get { return Estado == EstadoCampamentoEnCamino.Eligiendo && Campania != null && Campania.PuedeAbrirDefensaCampamento(); } }
  public bool PuedeForzar { get { return Estado == EstadoCampamentoEnCamino.Eligiendo; } }
  // Seguir de largo: no cuesta nada y el encuentro se pierde (ni el sequito ni el protector se unen).
  public bool PuedeIrse { get { return Estado == EstadoCampamentoEnCamino.Eligiendo; } }
  // Advertir siempre consume HorasAdvertir horas y abre una defensa de caravana: el panel debe avisarlo antes de elegir.
  public bool AdvertirConsumeTiempoEIniciaDefensa { get { return true; } }

  public string TextoIntroduccion
  {
    get { return TextoLlegada; }
  }

  internal static string TextoLlegada => VistaCampaniaUI.L(
            "La caravana divisa un campamento improvisado. Sus miembros no tienen lo necesario para escapar del Aliento Negro.",
            "The caravan comes across a makeshift camp. The survivors have little chance of outrunning the Black Breath on their own.",
            "A caravana avista um acampamento improvisado. Por conta própria, os sobreviventes dificilmente escaparão do Respiro Negro.",
            "车队发现一处临时营地。那里的人缺少逃离黑息所需的物资。");

  public string TextoSinEspacio
  {
    get { return Localizar("No hay espacio suficiente", "No room in the caravan", "Sem vaga na caravana"); }
  }

  CampaignManager Campania { get { return CampaignManager.Instance; } }

  // ------------------------------------------------------------------ Ciclo de vida
  // Lo llama CampaignManager al llegar al nodo. Si ya hay un encuentro pendiente lo conserva tal cual.
  public bool Iniciar()
  {
    CampaignManager campania = Campania;
    if (campania == null || campania.scMenuPersonajes == null || campania.scMenuSequito == null)
    {
      return false;
    }

    if (Pendiente)
    {
      NotificarCambio();
      return true;
    }

    LiberarProtector();
    UltimoResultado = null;
    FaccionAtacanteId = "";
    FaccionAtacanteNombre = "";

    int nivel = campania.scAtributosZona != null
      ? Mathf.Clamp(campania.scAtributosZona.FASE, 1, NivelMaximoProtector)
      : 1;

    Personaje protector = CrearProtector(campania, nivel);
    if (protector == null)
    {
      Debug.LogWarning("[CampamentoEnCamino] No se pudo generar el protector del campamento.");
      Estado = EstadoCampamentoEnCamino.Inactivo;
      NotificarCambio();
      return false;
    }

    SequitoId = SortearSequito(campania);
    Protector = protector;
    NombreProtector = protector.sNombre;
    IdClaseProtector = protector.IDClase;
    NivelProtector = Mathf.RoundToInt(protector.fNivelActual);
    RetratoProtector = protector.spRetrato;
    Estado = EstadoCampamentoEnCamino.Eligiendo;
    NotificarCambio();
    return true;
  }

  // Descarta el encuentro (nueva campania o carga de partida).
  public void Reiniciar()
  {
    LiberarProtector();
    EsperandoDefensa = false;
    Estado = EstadoCampamentoEnCamino.Inactivo;
    UltimoResultado = null;
    diferenciasEsperaBitacora = null;
    SequitoId = 0;
    FaccionAtacanteId = "";
    FaccionAtacanteNombre = "";
    NombreProtector = "";
    IdClaseProtector = 0;
    NivelProtector = 0;
    RetratoProtector = null;
    NotificarCambio();
  }

  // ------------------------------------------------------------------ Acciones
  public ResultadoCampamentoEnCamino Sobornar()
  {
    ResultadoCampamentoEnCamino rechazo = ValidarAccion(AccionCampamentoEnCamino.Sobornar);
    if (rechazo != null)
    {
      return rechazo;
    }

    if (!OroSuficiente)
    {
      return Rechazar(AccionCampamentoEnCamino.Sobornar, "oro_insuficiente");
    }

    CampaignManager campania = Campania;
    ResultadoCampamentoEnCamino resultado = NuevoResultado(AccionCampamentoEnCamino.Sobornar);
    var antes = new EventosAdmin.SituacionBitacora(campania);
    campania.CambiarOroActual(-CostoSoborno);
    resultado.oroGastado = CostoSoborno;
    campania.EscribirLogSinBitacora(Localizar("-La Caravana soborna a los del campamento. -500 Oro.",
        "-The caravan pays off the survivors at the camp. −500 Gold.",
        "-A caravana paga aos sobreviventes para que sigam viagem com ela. −500 de ouro."));

    campania.SinLineasDeBitacoraDeEvento(() => IncorporarGrupo(resultado, true));
    return Cerrar(resultado, antes.Diferencias(campania));
  }

  public ResultadoCampamentoEnCamino Advertir()
  {
    ResultadoCampamentoEnCamino rechazo = ValidarAccion(AccionCampamentoEnCamino.Advertir);
    if (rechazo != null)
    {
      return rechazo;
    }

    CampaignManager campania = Campania;
    if (!campania.PuedeAbrirDefensaCampamento())
    {
      return Rechazar(AccionCampamentoEnCamino.Advertir, "batalla_no_disponible");
    }

    ResultadoCampamentoEnCamino resultado = NuevoResultado(AccionCampamentoEnCamino.Advertir);

    if (campania.scMenuBatallas.TryElegirFaccionDefensaCampamento(out string idFaccion, out string nombreFaccion))
    {
      FaccionAtacanteId = idFaccion;
      FaccionAtacanteNombre = nombreFaccion;
    }

    resultado.horasConsumidas = HorasAdvertir;
    campania.EscribirLogSinBitacora(Localizar("-La Caravana pasa cinco horas intentando convencer a los del campamento del peligro.",
        "-The caravan spends five hours warning the survivors about the Black Breath.",
        "-A caravana passa cinco horas tentando alertar os sobreviventes sobre o Respiro Negro."));

    // A partir de aca el encuentro no admite otra accion: la defensa lo cierra.
    Estado = EstadoCampamentoEnCamino.DefensaEnCurso;
    resultado.defensaIniciada = true;
    NotificarCambio();

    // Las cinco horas pasan primero (con el indicador "el tiempo pasa", como en los asentamientos; el Aliento Negro
    // avanza durante ese tiempo) y recien despues salta la defensa.
    EsperandoDefensa = true;
    resultado.huboCombate = !campania.DebugIgnorarCombatesActivo;
    campania.StartCoroutine(PasarTiempoYAbrirDefensa());
    return resultado;
  }

  static Dictionary<GameObject, bool> OcultarInterfazCampania(CampaignManager campania)
  {
    Dictionary<GameObject, bool> estados = new Dictionary<GameObject, bool>();
    if (campania.goCanvas == null)
    {
      return estados;
    }

    Transform canvas = campania.goCanvas.transform;
    for (int i = 0; i < canvas.childCount; i++)
    {
      GameObject hijo = canvas.GetChild(i).gameObject;
      estados[hijo] = hijo.activeSelf;
      hijo.SetActive(false);
    }

    return estados;
  }

  static void RestaurarInterfazCampania(Dictionary<GameObject, bool> estados)
  {
    foreach (KeyValuePair<GameObject, bool> estado in estados)
    {
      if (estado.Key != null)
      {
        estado.Key.SetActive(estado.Value);
      }
    }
  }

  System.Collections.IEnumerator PasarTiempoYAbrirDefensa()
  {
    CampaignManager campania = Campania;
    if (campania != null)
    {
      var antes = new EventosAdmin.SituacionBitacora(campania);
      // Igual que las acciones de asentamiento: la interfaz de campaña se oculta mientras pasa el tiempo.
      Dictionary<GameObject, bool> estados = OcultarInterfazCampania(campania);
      campania.ComenzarBufferTextosFlotantesCampania();
      yield return campania.TranscurrirAccionCampania(HorasAdvertir, TipoAvanceTiempoCampania.Asentamiento);
      campania.FinalizarAccionTemporal();
      diferenciasEsperaBitacora = antes.Diferencias(campania);
      campania.FinalizarBufferTextosFlotantesCampania();
      RestaurarInterfazCampania(estados);
      if (campania.goUIPersonajeSequito != null)
      {
        campania.goUIPersonajeSequito.SetActive(false); // El panel del campamento ya se cerro al elegir.
      }
      campania.LiberarTextosRecursosSuspendidos();
      yield return null;
    }

    EsperandoDefensa = false;
    if (campania == null || Estado != EstadoCampamentoEnCamino.DefensaEnCurso)
    {
      yield break;
    }

    if (campania.DebugIgnorarCombatesActivo)
    {
      // Con los combates ignorados por debug no hay batalla: se toma como victoria.
      ResolverDefensa(true, false);
      yield break;
    }

    campania.AbrirDefensaCampamento();
  }

  public ResultadoCampamentoEnCamino Forzar()
  {
    ResultadoCampamentoEnCamino rechazo = ValidarAccion(AccionCampamentoEnCamino.Forzar);
    if (rechazo != null)
    {
      return rechazo;
    }

    CampaignManager campania = Campania;
    ResultadoCampamentoEnCamino resultado = NuevoResultado(AccionCampamentoEnCamino.Forzar);

    var antes = new EventosAdmin.SituacionBitacora(campania);
    int esperanzaAntes = campania.GetEsperanzaActual();
    campania.CambiarEsperanzaActual(-EsperanzaForzar);
    resultado.esperanzaPerdida = Mathf.Max(0, esperanzaAntes - campania.GetEsperanzaActual());
    campania.EscribirLogSinBitacora(Localizar("-La Caravana somete al protector del campamento y se queda con su séquito. -20 Esperanza.",
        "-The caravan overpowers the camp’s protector and forces the retinue to join. −20 Hope.",
        "-A caravana rende o protetor do acampamento e obriga o séquito a segui-la. −20 de Esperança."));

    // El protector queda fuera del reclutamiento; el sequito se une siempre.
    campania.SinLineasDeBitacoraDeEvento(() => IncorporarGrupo(resultado, false));
    return Cerrar(resultado, antes.Diferencias(campania));
  }

  public ResultadoCampamentoEnCamino Irse()
  {
    ResultadoCampamentoEnCamino rechazo = ValidarAccion(AccionCampamentoEnCamino.Irse);
    if (rechazo != null)
    {
      return rechazo;
    }

    ResultadoCampamentoEnCamino resultado = NuevoResultado(AccionCampamentoEnCamino.Irse);
    Campania.EscribirLogSinBitacora(Localizar("-La Caravana deja atrás el campamento sin intervenir.",
        "-The caravan leaves the camp behind without stopping.",
        "-A caravana deixa o acampamento para trás sem intervir."));

    LiberarProtector();
    return Cerrar(resultado);
  }

  // Lo llama MenuBatallas al terminar la defensa, con heridas y bajas ya aplicadas. Devuelve el texto para la pantalla de resultados.
  public string RegistrarResultadoDefensa(bool victoria)
  {
    if (Estado != EstadoCampamentoEnCamino.DefensaEnCurso)
    {
      return "";
    }

    return ResolverDefensa(victoria, true);
  }

  // ------------------------------------------------------------------ Internos
  string ResolverDefensa(bool victoria, bool huboCombate)
  {
    // Se cierra el estado primero: el encuentro se resuelve una sola vez aunque algo vuelva a llamar.
    Estado = EstadoCampamentoEnCamino.Resuelto;
    ResultadoCampamentoEnCamino resultado = NuevoResultado(AccionCampamentoEnCamino.Advertir);
    resultado.defensaIniciada = true;
    resultado.huboCombate = huboCombate;
    resultado.victoria = victoria;
    resultado.horasConsumidas = HorasAdvertir;

    var campania = Campania;
    var antes = new EventosAdmin.SituacionBitacora(campania);
    string texto;
    if (victoria)
    {
      campania.SinLineasDeBitacoraDeEvento(() => IncorporarGrupo(resultado, true));
      texto = ConstruirTextoResultado(resultado);
    }
    else
    {
      resultado.encuentroPerdido = true;
      LiberarProtector();
      Campania.EscribirLogSinBitacora(Localizar("-La Caravana no logró proteger el campamento. Nadie se une a la Caravana.",
        "-The caravan couldn’t hold off the attackers. The survivors scatter.",
        "-A caravana não consegue repelir o ataque. Os sobreviventes se dispersam."));
      texto = Localizar("El campamento se perdió. Nadie se une a la Caravana.",
        "The camp is lost. None of the survivors join the caravan.",
        "O acampamento foi perdido. Nenhum dos sobreviventes segue com a caravana.");
    }

    UltimoResultado = resultado;
    var cambios = diferenciasEsperaBitacora ?? new List<string>();
    cambios.AddRange(antes.Diferencias(campania));
    diferenciasEsperaBitacora = null;
    NotificarResuelto(resultado, cambios);
    return texto;
  }

  ResultadoCampamentoEnCamino ValidarAccion(AccionCampamentoEnCamino accion)
  {
    if (Campania == null || Estado == EstadoCampamentoEnCamino.Inactivo || Estado == EstadoCampamentoEnCamino.Resuelto)
    {
      return Rechazar(accion, "sin_encuentro");
    }

    if (Estado == EstadoCampamentoEnCamino.DefensaEnCurso)
    {
      return Rechazar(accion, "defensa_en_curso");
    }

    return null;
  }

  ResultadoCampamentoEnCamino Rechazar(AccionCampamentoEnCamino accion, string motivo)
  {
    return new ResultadoCampamentoEnCamino { accion = accion, ejecutada = false, motivoRechazo = motivo };
  }

  ResultadoCampamentoEnCamino NuevoResultado(AccionCampamentoEnCamino accion)
  {
    return new ResultadoCampamentoEnCamino
    {
      accion = accion,
      ejecutada = true,
      sequitoId = SequitoId,
      nombreSequito = NombreSequito,
      nombreProtector = NombreProtector,
      idClaseProtector = IdClaseProtector,
      nombreClaseProtector = NombreClaseProtector,
      nivelProtector = NivelProtector
    };
  }

  // Sobornar y Forzar cierran el encuentro en el mismo momento.
  ResultadoCampamentoEnCamino Cerrar(ResultadoCampamentoEnCamino resultado, List<string> cambios = null)
  {
    Estado = EstadoCampamentoEnCamino.Resuelto;
    UltimoResultado = resultado;
    NotificarResuelto(resultado, cambios);
    return resultado;
  }

  // Incorpora el sequito y, si corresponde y hay plaza AHORA, al protector. Si el protector no se une se descarta.
  void IncorporarGrupo(ResultadoCampamentoEnCamino resultado, bool intentarProtector)
  {
    CampaignManager campania = Campania;

    if (campania.scMenuSequito.TieneSequito(SequitoId))
    {
      resultado.sequitoYaEstabaPresente = true;
      campania.EscribirLogSinBitacora(Localizar("-El séquito del campamento ya formaba parte de la Caravana.",
        "-The camp’s retinue was already traveling with the caravan.",
        "-O séquito do acampamento já viajava com a caravana."));
    }
    else
    {
      campania.scMenuSequito.AgregarSequito(SequitoId);
      resultado.sequitoIncorporado = campania.scMenuSequito.TieneSequito(SequitoId);
    }

    if (intentarProtector)
    {
      if (campania.IncorporarPersonajeCandidato(Protector))
      {
        resultado.protectorIncorporado = true;
        Protector = null; // Ya es un personaje de la caravana; se conservan las copias para mostrar.
      }
      else
      {
        resultado.protectorSinPlaza = true;
        campania.EscribirLogSinBitacora(Localizar("-No hay espacio suficiente en la Caravana: el protector del campamento no se une.",
        "-The camp’s protector stays behind. There’s no room in the caravan.",
        "-O protetor do acampamento fica para trás por falta de vaga na caravana."));
      }
    }

    LiberarProtector();
  }

  string ConstruirTextoResultado(ResultadoCampamentoEnCamino resultado)
  {
    List<string> partes = new List<string>(2);
    if (resultado.sequitoIncorporado)
    {
      partes.Add(Traducir("Se une: ") + resultado.nombreSequito + ".");
    }
    else if (resultado.sequitoYaEstabaPresente)
    {
      partes.Add(Localizar("El séquito del campamento ya formaba parte de la Caravana.",
        "The camp’s retinue was already traveling with the caravan.",
        "O séquito do acampamento já viajava com a caravana."));
    }

    if (resultado.protectorIncorporado)
    {
      partes.Add(Traducir("Se une: ") + resultado.nombreProtector + ".");
    }
    else if (resultado.protectorSinPlaza)
    {
      partes.Add(TextoSinEspacio + ".");
    }

    return string.Join(" ", partes);
  }

  // Destruye el protector si no llego a unirse. No toca a un personaje que ya es de la caravana.
  void LiberarProtector()
  {
    if (Protector == null)
    {
      return;
    }

    if (Campania != null)
    {
      Campania.DescartarPersonajeCandidato(Protector);
    }

    Protector = null;
  }

  Personaje CrearProtector(CampaignManager campania, int nivel)
  {
    List<int> faltantes = new List<int>();
    List<int> todas = new List<int>();
    for (int clase = PrimeraClase; clase <= UltimaClase; clase++)
    {
      todas.Add(clase);
      if (campania.CuantosPersonajesSonDeTalClase(clase) == 0)
      {
        faltantes.Add(clase);
      }
    }

    // Se sortea entre las clases que faltan; si la caravana ya las tiene todas, entre todas.
    List<int> orden = faltantes.Count > 0 ? faltantes : todas;
    Mezclar(orden);

    for (int i = 0; i < orden.Count; i++)
    {
      Personaje protector = campania.CrearPersonajeCandidato(orden[i], nivel);
      if (protector != null)
      {
        return protector;
      }
    }

    return null;
  }

  int SortearSequito(CampaignManager campania)
  {
    List<int> sinTener = new List<int>();
    List<int> todos = new List<int>();
    for (int id = PrimerSequitoSorteable; id <= UltimoSequitoSorteable; id++)
    {
      todos.Add(id);
      if (!campania.scMenuSequito.TieneSequito(id))
      {
        sinTener.Add(id);
      }
    }

    List<int> pool = sinTener.Count > 0 ? sinTener : todos;
    return pool[UnityEngine.Random.Range(0, pool.Count)];
  }

  static void Mezclar(List<int> lista)
  {
    for (int i = 0; i < lista.Count; i++)
    {
      int j = UnityEngine.Random.Range(i, lista.Count);
      int temporal = lista[i];
      lista[i] = lista[j];
      lista[j] = temporal;
    }
  }

  void NotificarCambio()
  {
    try
    {
      AlCambiar?.Invoke();
    }
    catch (Exception excepcion)
    {
      Debug.LogException(excepcion);
    }
  }

  void NotificarResuelto(ResultadoCampamentoEnCamino resultado, List<string> cambios)
  {
    // El nodo recien se da por despejado cuando el encuentro se resolvio.
    if (Campania != null && Campania.scMapaManager != null && Campania.scMapaManager.nodoActual != null)
    {
      Campania.scMapaManager.nodoActual.nodoDespejado = true;
    }

    RegistrarResultadoEnBitacora(resultado, cambios);
    try
    {
      AlResolverse?.Invoke(resultado);
    }
    catch (Exception excepcion)
    {
      Debug.LogException(excepcion);
    }

    NotificarCambio();
  }

  void RegistrarResultadoEnBitacora(ResultadoCampamentoEnCamino r, List<string> cambios)
  {
    var campania = Campania;
    if (campania == null || !r.ejecutada) return;
    string T(string es, string en, string pt, string zh) => BitacoraTextos.T(es, en, pt, zh);
    string accion = r.accion switch
    {
      AccionCampamentoEnCamino.Sobornar => T("Sobornar", "Bribe", "Subornar", "贿赂"),
      AccionCampamentoEnCamino.Advertir => T("Advertir del peligro", "Warn them of the danger", "Avisar do perigo", "警告危险"),
      AccionCampamentoEnCamino.Forzar => T("Forzar al protector", "Overpower the protector", "Render o protetor", "制服护卫"),
      AccionCampamentoEnCamino.Irse => T("Irse", "Leave", "Ir embora", "离开"),
      _ => ""
    };
    if (accion.Length == 0) return;

    var partes = new List<string>();
    if (r.encuentroPerdido)
      partes.Add(T("El campamento se perdió. Nadie se unió", "The camp was lost. No one joined",
                   "O acampamento foi perdido. Ninguém se juntou", "营地失守，无人加入"));
    else if (r.huboCombate && r.victoria)
      partes.Add(T("Campamento defendido", "Camp defended", "Acampamento defendido", "成功守住营地"));
    if (r.sequitoIncorporado)
      partes.Add(T("Séquito incorporado: ", "Retinue joined: ", "Séquito incorporado: ", "随从加入：") + r.nombreSequito);
    else if (r.sequitoYaEstabaPresente)
      partes.Add(T("El séquito ya viajaba con la caravana", "The retinue was already with the caravan",
                   "O séquito já viajava com a caravana", "随从已在商队中"));
    // La lista de deltas ya incluye el nombre del Protector cuando se incorpora.
    if (r.protectorSinPlaza)
      partes.Add(T("El protector no se unió: sin plaza", "The protector did not join: no room",
                   "O protetor não se juntou: sem vaga", "护卫未加入：没有空位"));
    if (r.accion == AccionCampamentoEnCamino.Irse)
      partes.Add(T("Sin intervenir", "No intervention", "Sem intervir", "未介入"));
    if (cambios != null) partes.AddRange(cambios);
    string titulo = T("Campamento en el camino", "Roadside Camp", "Acampamento na estrada", "路边营地");
    campania.EscribirLogEnBitacoraSinTextoFlotante(titulo + ": " + accion
      + (partes.Count == 0 ? "" : " · " + string.Join(" · ", partes)));
  }

  static string Localizar(string español, string inglés, string portugués)
  {
    return TRADU.i?.nIdioma switch
    {
      TRADU.IdiomaIngles => inglés,
      TRADU.IdiomaPortugues => portugués,
      _ => Traducir(español)
    };
  }

  static string Traducir(string texto)
  {
    return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
  }

  static string ObtenerNombreSequito(int id)
  {
    switch (id)
    {
      case 4: return Traducir("Séquito de Artistas");
      case 5: return Traducir("Séquito de Herboristas");
      case 6: return Traducir("Séquito de Desertores");
      case 7: return Traducir("Séquito de Cronistas");
      case 8: return Traducir("Séquito de Refugiados");
      case 9: return Traducir("Séquito de Nobles");
      case 10: return Traducir("Séquito de Clérigos");
      case 11: return Traducir("Séquito de Esclavos");
      default: return Traducir("Séquito");
    }
  }

  static string ObtenerNombreClase(int id)
  {
    switch (id)
    {
      case 1: return Traducir("Caballero");
      case 2: return Traducir("Explorador");
      case 3: return Traducir("Purificadora");
      case 4: return Traducir("Acechador");
      case 5: return Traducir("Canalizador");
      case 6: return Traducir("Duelista");
      case 7: return BitacoraTextos.NombreClase(7); // Alabardero: texto inline
      default: return "";
    }
  }
}
