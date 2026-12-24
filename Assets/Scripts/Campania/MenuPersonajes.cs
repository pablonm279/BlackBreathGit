using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;
using static PersonajeTraitCatalog;
//using UnityEditor.SearchService;

public partial class MenuPersonajes : MonoBehaviour
{
  readonly List<FilaRasgo> filasRasgos = new();

  public List<Personaje> listaPersonajes = new List<Personaje>(); //La lista que posee los personajes activos


  public GameObject prefabBtnPersonaje;
  public GameObject contenedorUIPersonajes;
  public Equipo scEquipo;

  public Actividades scActividades;


  public Sprite Male001;
  public Sprite Male002;
  public Sprite Male003; //Explorador
  public Sprite Male004; //Acechador
  public Sprite Male005; //Canalizador

  public Sprite Female001; //Purificadora
  public Sprite Female002; //Duelista

  public GameObject clasePreview;

  public GameObject clasePreviewCaballero;
  public GameObject clasePreviewExplorador;
  public GameObject clasePreviewAcechador;
  public GameObject clasePreviewCanalizador;
  public GameObject clasePreviewPurificadora;
  public GameObject clasePreviewDuelista;
  public GameObject clasePreviewAlabardero; // PROVISORIO: sin panel en la escena todavia (queda vacio)

  public Personaje pSel;

  //Base Stats personaje
  [SerializeField] TextMeshProUGUI txtNombre;
  [SerializeField] TextMeshProUGUI txtClase;
  [SerializeField] TextMeshProUGUI txtExperiencia;
  [SerializeField] TextMeshProUGUI txtNivel;
  [SerializeField] TextMeshProUGUI txtHP;
  [SerializeField] TextMeshProUGUI txtFuerza;
  [SerializeField] TextMeshProUGUI txtAgi;
  [SerializeField] TextMeshProUGUI txtPoder;
  [SerializeField] TextMeshProUGUI txtIniciativa;
  [SerializeField] TextMeshProUGUI txtApMax;
  [SerializeField] TextMeshProUGUI txtValMax;
  [SerializeField] TextMeshProUGUI txtArmadura;
  [SerializeField] TextMeshProUGUI txtDefensa;
  [SerializeField] TextMeshProUGUI txtTSReflejo;
  [SerializeField] TextMeshProUGUI txtTSFortaleza;
  [SerializeField] TextMeshProUGUI txtTSMental;
  [SerializeField] TextMeshProUGUI txtResFuego;
  [SerializeField] TextMeshProUGUI txtResRayo;
  [SerializeField] TextMeshProUGUI txtResHielo;
  [SerializeField] TextMeshProUGUI txtResArcano;
  [SerializeField] TextMeshProUGUI txtResAcido;
  [SerializeField] TextMeshProUGUI txtResNecro;
  [SerializeField] TextMeshProUGUI txtResDivino;
  [SerializeField] TextMeshProUGUI txtDiasViajado;
  [SerializeField] TextMeshProUGUI txtEnemigosEliminados;
  [SerializeField] TextMeshProUGUI txtDanioHecho;
  [SerializeField] TextMeshProUGUI txtDanioRecibido;
  [SerializeField] TextMeshProUGUI txtVecesDerribado;

  [SerializeField] TextMeshProUGUI txtContenedorRasgos;
  [SerializeField] TextMeshProUGUI txtCapacidadPersonajes;

  [SerializeField] Image imCorazon;
  [SerializeField] Image imMedalla;
  [SerializeField] Image RetratoGrande;
  [SerializeField] Image SombraRetratoGrande;

  [SerializeField] GameObject EstadosContainer;
  [SerializeField] GameObject EcharContainer;
  [SerializeField] TextMeshProUGUI txtEchar;

  private GameObject prefabEstadoCampania;
  private UIEstadoPersonajeCamp iconoHeridaSeleccionada;

  private void Awake()
  {
    AsegurarTextoCapacidadPersonajes();
  }

  private void OnDisable()
  {
    if (scEquipo != null)
    {
      scEquipo.CerrarInventario();
    }

    LimpiarSeleccionVisual();
  }

  private void ActualizarPreviewClaseSeleccionada()
  {
    if (clasePreview == null)
    {
      return;
    }

    if (clasePreviewCaballero != null) clasePreviewCaballero.SetActive(false);
    if (clasePreviewExplorador != null) clasePreviewExplorador.SetActive(false);
    if (clasePreviewAcechador != null) clasePreviewAcechador.SetActive(false);
    if (clasePreviewCanalizador != null) clasePreviewCanalizador.SetActive(false);
    if (clasePreviewPurificadora != null) clasePreviewPurificadora.SetActive(false);
    if (clasePreviewDuelista != null) clasePreviewDuelista.SetActive(false);
    if (clasePreviewAlabardero != null) clasePreviewAlabardero.SetActive(false);

    if (pSel == null)
    {
      return;
    }

    switch (pSel.IDClase)
    {
      case 1:
        if (clasePreviewCaballero != null) clasePreviewCaballero.SetActive(true);
        break;
      case 2:
        if (clasePreviewExplorador != null) clasePreviewExplorador.SetActive(true);
        break;
      case 3:
        if (clasePreviewPurificadora != null) clasePreviewPurificadora.SetActive(true);
        break;
      case 4:
        if (clasePreviewAcechador != null) clasePreviewAcechador.SetActive(true);
        break;
      case 5:
        if (clasePreviewCanalizador != null) clasePreviewCanalizador.SetActive(true);
        break;
      case 6:
        if (clasePreviewDuelista != null) clasePreviewDuelista.SetActive(true);
        break;
      case 7:
        if (clasePreviewAlabardero != null) clasePreviewAlabardero.SetActive(true);
        break;
    }
  }

  public void abrirClasePreview()
  {
    if (clasePreview != null)
    {
      clasePreview.SetActive(true);
      ActualizarPreviewClaseSeleccionada();
    }
  }

  public void cerrarClasePreview()
  {
    if (clasePreview != null)
    {
      clasePreview.SetActive(false);
    }
  }

  private void Update()
  {
    if (!EntradaTextoUI.BloquearAtajos && EntradaMando.EscapeDown() && clasePreview != null && clasePreview.activeInHierarchy)
    {
      cerrarClasePreview();
    }
  }

  public void AbrirEchar()
  {
    if (EcharContainer == null)
    {
      return;
    }

    ActualizarTextoEchar();
    EcharContainer.SetActive(!EcharContainer.activeInHierarchy);
  }

  public void PrepararYAbrirMenu(Personaje personajeInicial = null)
  {
    AsegurarTextoCapacidadPersonajes();
    ActualizarTextoCapacidadPersonajes();

    if (listaPersonajes.Count == 0)
    {
      ActualizarLista();
      ForzarRebuildInmediato();
      return;
    }

    Personaje personajeBase = personajeInicial != null && !personajeInicial.Camp_Muerto
      ? personajeInicial
      : listaPersonajes.Find(p => p != null && !p.Camp_Muerto);
    if (pSel != personajeBase) yaTiroHabRand = false;
    pSel = personajeBase != null ? personajeBase : listaPersonajes[0];
    if (scEquipo != null)
    {
      scEquipo.ConfigurarClickDerechoSlots(this);
    }
    if (ListaVisualPersonajesSincronizada())
    {
      RefrescarBotonesExistentes();
    }
    else
    {
      ActualizarLista();
    }
    ActualizarTextoCapacidadPersonajes();
    CancelInvoke("ActualizarInfo");
    ActualizarInfo();
    if (scEquipo != null)
    {
      // Al cambiar de personaje con el inventario abierto, la lista (por ejemplo "Solo equipables") se recalcula para el nuevo.
      scEquipo.RefrescarInventarioSiAbierto();
    }
    // El libro usa posiciones explícitas y no necesita reconstruir todos los Canvas.
    if (!UsaLibro) ForzarRebuildInmediato();
  }

  private bool ListaVisualPersonajesSincronizada()
  {
    if (contenedorUIPersonajes == null)
    {
      return false;
    }

    int personajesVisibles = 0;
    foreach (Personaje pers in listaPersonajes)
    {
      if (pers != null && !pers.Camp_Muerto)
      {
        personajesVisibles++;
      }
    }

    if (contenedorUIPersonajes.transform.childCount != personajesVisibles)
    {
      return false;
    }

    foreach (Transform child in contenedorUIPersonajes.transform)
    {
      btnPersonaje btn = child.GetComponent<btnPersonaje>();
      if (btn == null || btn.personajeRepresentado == null || btn.personajeRepresentado.Camp_Muerto)
      {
        return false;
      }
    }

    return true;
  }

  private void RefrescarBotonesExistentes()
  {
    if (contenedorUIPersonajes == null)
    {
      return;
    }

    bool mostrarSeleccion = DebeMostrarSeleccionVisual();

    foreach (Transform child in contenedorUIPersonajes.transform)
    {
      btnPersonaje btn = child.GetComponent<btnPersonaje>();

      if (btn != null)
      {
        btn.RepresentarTodo();
        btn.SetSeleccionado(mostrarSeleccion && pSel == btn.personajeRepresentado);
      }
    }
  }

  private void LimpiarSeleccionVisual()
  {
    if (contenedorUIPersonajes == null)
    {
      return;
    }

    foreach (Transform child in contenedorUIPersonajes.transform)
    {
      btnPersonaje btn = child.GetComponent<btnPersonaje>();
      if (btn != null)
      {
        btn.SetSeleccionado(false);
      }
    }
  }

  private bool DebeMostrarSeleccionVisual()
  {
    return isActiveAndEnabled && gameObject.activeInHierarchy;
  }

  public void RefrescarListaVisual()
  {
    if (ListaVisualPersonajesSincronizada())
    {
      RefrescarBotonesExistentes();
    }
    else
    {
      ActualizarLista();
    }
  }

  private void AsegurarTextoCapacidadPersonajes()
  {
    if (txtCapacidadPersonajes != null || txtNombre == null)
    {
      return;
    }

    Transform parent = txtNombre.transform.parent;
    if (parent == null)
    {
      return;
    }

    GameObject goCapacidad = Instantiate(txtNombre.gameObject, parent);
    goCapacidad.name = "txtCapacidadPersonajes";
    txtCapacidadPersonajes = goCapacidad.GetComponent<TextMeshProUGUI>();
    if (txtCapacidadPersonajes == null)
    {
      return;
    }

    RectTransform rt = txtCapacidadPersonajes.rectTransform;
    if (rt != null)
    {
      rt.anchorMin = new Vector2(1f, 1f);
      rt.anchorMax = new Vector2(1f, 1f);
      rt.pivot = new Vector2(1f, 1f);
      rt.anchoredPosition = new Vector2(-12f, -12f);
      rt.sizeDelta = new Vector2(120f, rt.sizeDelta.y);
    }

    txtCapacidadPersonajes.alignment = TextAlignmentOptions.TopRight;
    txtCapacidadPersonajes.fontSize = txtNombre.fontSize * 0.8f;
    txtCapacidadPersonajes.raycastTarget = false;
    txtCapacidadPersonajes.text = string.Empty;
  }

  private void ActualizarTextoCapacidadPersonajes()
  {
    if (txtCapacidadPersonajes == null)
    {
      AsegurarTextoCapacidadPersonajes();
    }

    if (txtCapacidadPersonajes == null)
    {
      return;
    }

    int actuales = CampaignManager.Instance != null ? CampaignManager.Instance.CuantosPersonajesActivos() : 0;
    int maximos = CampaignManager.Instance != null ? CampaignManager.Instance.ObtenerCapacidadMaximaPersonajes() : 4;
    txtCapacidadPersonajes.text = actuales + "/" + maximos;
  }

  public void ActualizarLista()
  {
    if (contenedorUIPersonajes == null)
    {
      ActualizarTextoCapacidadPersonajes();
      return;
    }

    foreach (Transform transform in contenedorUIPersonajes.transform)//Esto remueve los botones anteriores antes de recalcular que botones corresponden
    {
      Destroy(transform.gameObject);
    }

    foreach (Personaje pers in listaPersonajes)
    {
      if (!pers.Camp_Muerto)
      {
        GameObject btnPers = Instantiate(prefabBtnPersonaje, contenedorUIPersonajes.transform);
        btnPersonaje btn = btnPers.GetComponent<btnPersonaje>();
        if (btn != null)
        {
          btn.personajeRepresentado = pers;
          btn.ConfigurarHoverMenuPersonajesCampania(true);
        }
      }

    }

    foreach (Transform child in contenedorUIPersonajes.transform)
    {
      // Intenta obtener el componente btnPersonaje del hijo
      btnPersonaje btn = child.GetComponent<btnPersonaje>();

      if (btn != null) // Asegúrate de que el componente btnPersonaje exista
      {
        btn.RepresentarTodo();
        btn.SetSeleccionado(DebeMostrarSeleccionVisual() && pSel == btn.personajeRepresentado);
      }
    }

    ActualizarTextoCapacidadPersonajes();


  }


  public void SeleccionarPersonaje(Personaje pers, GameObject btnPers)
  {
    if (pers == null) return;

    if (pSel != pers) yaTiroHabRand = false;
    pSel = pers;
    RuntimeAnalytics.TrackDesign("characters", "select", RuntimeAnalytics.ClassToken(pSel));
    RefrescarBotonesExistentes();
    ActualizarTextoEcharSiAbierto();

    CancelInvoke("ActualizarInfo");
    ActualizarInfo();
    if (clasePreview != null && clasePreview.activeInHierarchy)
    {
      ActualizarPreviewClaseSeleccionada();
    }
    if (scEquipo != null)
    {
      scEquipo.RefrescarInventarioSiAbierto();
    }
    if (!libro || !libro.isActiveAndEnabled) ForzarRebuildInmediato();

  }

  public void EcharPersonajeSeleccionado()
  {
    if (pSel == null)
    {
      return;
    }

    Personaje personajeAEchar = pSel;
    int esperanzaPerdida = Mathf.Max(1, (int)personajeAEchar.fNivelActual) * 2;

    if (scEquipo != null)
    {
      scEquipo.CerrarInventario();
    }

    DestruirItemEquipadoSiExiste(personajeAEchar.itemArma);
    DestruirItemEquipadoSiExiste(personajeAEchar.itemArmadura);
    DestruirItemEquipadoSiExiste(personajeAEchar.Accesorio1);
    DestruirItemEquipadoSiExiste(personajeAEchar.Accesorio2);
    DestruirItemEquipadoSiExiste(personajeAEchar.Consumible1);
    DestruirItemEquipadoSiExiste(personajeAEchar.Consumible2);

    listaPersonajes.Remove(personajeAEchar);

    if (CampaignManager.Instance != null)
    {
      CampaignManager.Instance.CambiarEsperanzaActual(-esperanzaPerdida);
    }

    Destroy(personajeAEchar.gameObject);

    Personaje siguiente = listaPersonajes.Find(p => p != null && !p.Camp_Muerto);
    pSel = siguiente;

    if (pSel == null)
    {
      ActualizarLista();
      ActualizarTextoCapacidadPersonajes();
      if (EcharContainer != null)
      {
        EcharContainer.SetActive(false);
      }
      gameObject.SetActive(false);
      return;
    }
    AbrirEchar();
    PrepararYAbrirMenu(pSel);

  }

  private void DestruirItemEquipadoSiExiste(Item item)
  {
    if (item == null)
    {
      return;
    }

    if (scEquipo != null)
    {
      scEquipo.listInventario.Remove(item.gameObject);
    }

    Destroy(item.gameObject);
  }

  private void ActualizarTextoEcharSiAbierto()
  {
    if (EcharContainer != null && EcharContainer.activeInHierarchy)
    {
      ActualizarTextoEchar();
    }
  }

  private void ActualizarTextoEchar()
  {
    if (txtEchar == null)
    {
      return;
    }

    if (pSel == null)
    {
      txtEchar.text = string.Empty;
      return;
    }

    int esperanzaPerdida = Mathf.Max(1, (int)pSel.fNivelActual) * 2;
    txtEchar.text =
      TRADU.i.Traducir("Echar a ")
      + pSel.sNombre
      + TRADU.i.Traducir(" hará que se pierdan ")
      + esperanzaPerdida
      + TRADU.i.Traducir(" Esperanza. ¿Continuar?");
  }



  public void ActualizarInfo()
  {
    if (loteLibro) return;
    if (pSel == null)
    {
      return;
    }

    if (CampaignManager.Instance != null)
    {
      CampaignManager.Instance.SincronizarAparienciaVisualPersonaje(pSel);
    }

    pSel.NormalizarPuntosPendientesPorNivelActual();
    SelPos(pSel.iPuestoDeseado);
    //Clase
    switch (pSel.IDClase)
    {
      case 1: txtClase.text = TRADU.i.Traducir("Caballero"); break;
      case 2: txtClase.text = TRADU.i.Traducir("Explorador"); break;
      case 3: txtClase.text = TRADU.i.Traducir("Purificadora"); break;
      case 4: txtClase.text = TRADU.i.Traducir("Acechador"); break;
      case 5: txtClase.text = TRADU.i.Traducir("Canalizador"); break;
      case 6: txtClase.text = TRADU.i.Traducir("Duelista"); break;
      case 7: txtClase.text = BitacoraTextos.NombreClase(7); break; // texto inline: no requiere clave en TRADU
        //----


    }
    if (contenedorUIPersonajes != null)
    {
      bool mostrarSeleccion = DebeMostrarSeleccionVisual();
      foreach (Transform transform in contenedorUIPersonajes.transform)//Esto remueve los botones anteriores antes de recalcular que botones corresponden
      {
        btnPersonaje btn = transform.gameObject.GetComponent<btnPersonaje>();
        if (btn != null)
        {
          btn.representarVida();
          btn.RepresentarIconos();
          btn.SetSeleccionado(mostrarSeleccion && pSel == btn.personajeRepresentado);
        }
      }
    }

    RepresentarRasgos();
    scEquipo.ActualizarEquipo(pSel);
    scActividades.ActualizarActividades();
    ActualizarListaHabilidades();

      

    //Info
    txtNombre.text = pSel.sNombre;
    if (RetratoGrande != null)
    {
      Sprite ficha = ObtenerIlustracionFicha(pSel);
      RetratoGrande.sprite = ficha;
      FichaPersonajeCampania.AplicarFiltro(RetratoGrande);
      if (SombraRetratoGrande != null) SombraRetratoGrande.sprite = ficha;
    }
    RepresentarEstadosCampaniaSeleccionado();
    RepresentarCicatricesRetrato();
    float experienciaNecesaria = pSel.ObtenerExperienciaNecesariaParaProximoNivel();
    //txtExperiencia.text = $"" + pSel.fExperienciaActual + "/" + experienciaNecesaria;
    txtNivel.text = "" + pSel.fNivelActual;
    float vidaActualEscalada = pSel.ObtenerVidaActualConFuerza(scEquipo.BuffTOTALEQUIPOhpMax, scEquipo.BuffTOTALEQUIPOFuerza);
    float vidaMaxEscalada = pSel.ObtenerVidaMaximaConFuerza(scEquipo.BuffTOTALEQUIPOhpMax, scEquipo.BuffTOTALEQUIPOFuerza);
    imCorazon.fillAmount = Mathf.Clamp01(vidaActualEscalada / vidaMaxEscalada);
    txtHP.text = "" + (int)vidaActualEscalada + "/" + (int)vidaMaxEscalada;
    imMedalla.fillAmount = Mathf.Clamp01((float)pSel.fExperienciaActual / experienciaNecesaria);
    txtFuerza.text = TRADU.i.Traducir("Fuerza: ") + (pSel.iFuerza + scEquipo.BuffTOTALEQUIPOFuerza);
    txtAgi.text = TRADU.i.Traducir("Agilidad: ") + (pSel.iAgi + scEquipo.BuffTOTALEQUIPOAgi);
    txtPoder.text = TRADU.i.Traducir("Poder: ") + (pSel.iPoder + scEquipo.BuffTOTALEQUIPOPoder);
    txtIniciativa.text = TRADU.i.Traducir("Iniciativa: ") + (pSel.IniciativaCampania + scEquipo.BuffTOTALEQUIPOIniciativa);
    var modificadoresHerida = SistemaHeridasCampania.ModificadoresCombate(pSel.GravedadHerida);
    RepresentarEstadisticaConHerida(txtApMax, "PA: ",
      Mathf.RoundToInt(pSel.iApMax + scEquipo.BuffTOTALEQUIPOApMax), modificadoresHerida.apMax);
    txtValMax.text = TRADU.i.Traducir("Valentía: ") + (pSel.iValMax + scEquipo.BuffTOTALEQUIPOValMax);
    txtArmadura.text = TRADU.i.Traducir("Armadura: ") + (pSel.iArmadura + scEquipo.BuffTOTALEQUIPOArmadura);
    RepresentarEstadisticaConHerida(txtDefensa, "Defensa: ",
      Mathf.RoundToInt(pSel.ObtenerDefensaTotalConAgilidad(scEquipo.BuffTOTALEQUIPODefensa, scEquipo.BuffTOTALEQUIPOAgi)),
      modificadoresHerida.defensa);
    txtTSReflejo.text = TRADU.i.Traducir("-Reflejos: ") + (pSel.iTSReflejo + scEquipo.BuffTOTALEQUIPOTSReflejo);
    txtTSFortaleza.text = TRADU.i.Traducir("-Fortaleza: ") + (pSel.iTSFortaleza + scEquipo.BuffTOTALEQUIPOTSFortaleza);
    txtTSMental.text = TRADU.i.Traducir("-Mental: ") + (pSel.MentalCampania + scEquipo.BuffTOTALEQUIPOTSMental);
    txtResFuego.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.ObtenerResElementalConPoder(pSel.iResFuego, scEquipo.BuffTOTALEQUIPOResFuego, scEquipo.BuffTOTALEQUIPOPoder), false);
    txtResRayo.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.ObtenerResElementalConPoder(pSel.iResRayo, scEquipo.BuffTOTALEQUIPOResRayo, scEquipo.BuffTOTALEQUIPOPoder), false);
    txtResHielo.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.ObtenerResElementalConPoder(pSel.iResHielo, scEquipo.BuffTOTALEQUIPOResHielo, scEquipo.BuffTOTALEQUIPOPoder), false);
    txtResArcano.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.ObtenerResElementalConPoder(pSel.iResArcano, scEquipo.BuffTOTALEQUIPOResArcano, scEquipo.BuffTOTALEQUIPOPoder), false);
    txtResAcido.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.ObtenerResElementalConPoder(pSel.iResAcido, scEquipo.BuffTOTALEQUIPOResAcido, scEquipo.BuffTOTALEQUIPOPoder), false);
    txtResNecro.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.iResNecro + scEquipo.BuffTOTALEQUIPOResNecro, false);
    txtResDivino.text = Unidad.TextoPorcentajeResistenciaElemental(pSel.iResDivino + scEquipo.BuffTOTALEQUIPOResDivino, false);
    if (txtDiasViajado != null)
    {
      txtDiasViajado.text = CampaignManager.Instance != null
        ? CampaignManager.Instance.FormatearDuracionHoras(Mathf.Floor(pSel.HorasViajadas))
        : pSel.DiasViajado.ToString();
    }
    if (txtEnemigosEliminados != null) { txtEnemigosEliminados.text = pSel.EnemigosEliminados.ToString(); }
    if (txtDanioHecho != null) { txtDanioHecho.text = pSel.DanioHecho.ToString(); }
    if (txtDanioRecibido != null) { txtDanioRecibido.text = pSel.DanioRecibido.ToString(); }
    if (txtVecesDerribado != null) { txtVecesDerribado.text = pSel.VecesDerribado.ToString(); }

    revisionLibro++;
    CancelInvoke("ActualizarInfoNivel");
    Invoke("ActualizarInfoNivel", 0.05f);
    EmitirEstadoPuntosTutorial();
  }

  private void RepresentarEstadisticaConHerida(TextMeshProUGUI texto, string etiqueta, int valor, int ajuste)
  {
    texto.text = TRADU.i.Traducir(etiqueta) + valor;
    if (ajuste < 0 && !pSel.Camp_Muerto)
    {
      texto.text += TooltipAtributoHojaPersonaje.SufijoPenalizacionHerida(ajuste);
    }

    if (texto.TryGetComponent(out TooltipAtributoHojaPersonaje tooltip))
    {
      tooltip.VincularPenalizacionHerida(texto, iconoHeridaSeleccionada);
    }
  }

  private void EmitirEstadoPuntosTutorial()
  {
    if (pSel == null)
    {
      return;
    }

    int puntosAtributo = Mathf.Max(0, pSel.NivelPuntoAtributo);
    int puntosHabilidad = Mathf.Max(0, pSel.NivelPuntoHabilidad);
    TutorialEvents.Emit(new TutorialEventPayload(TutorialEventNames.CampaignCharacterPointsChanged, pSel.gameObject)
      .Add("classId", pSel.IDClase)
      .Add("isAcechador", pSel.IDClase == 4 ? 1 : 0)
      .Add("attributePoints", puntosAtributo)
      .Add("skillPoints", puntosHabilidad)
      .Add("noAttributeOrSkillPoints", puntosAtributo == 0 && puntosHabilidad == 0 ? 1 : 0));
  }

  private void RepresentarEstadosCampaniaSeleccionado()
  {
    LimpiarEstadosCampaniaSeleccionado();

    if (EstadosContainer == null || pSel == null || pSel.Camp_Muerto)
    {
      return;
    }

    if (pSel.EstaMoribundo)
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Moribundo);
    }
    else if (pSel.GravedadHerida == GravedadHeridaCampania.Grave)
    {
      iconoHeridaSeleccionada = CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.HeridaGrave);
    }
    else if (pSel.Camp_Herido)
    {
      iconoHeridaSeleccionada = CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Herido);
    }

    if (pSel.EstaEnCamilla)
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.EnCamilla);
    }

    if (pSel.Camp_Corrupto)
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Corrupto);
    }

    if (pSel.EstaEnfermo())
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Enfermo);
    }

    if (pSel.TieneResaca) CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Resaca);
    if (pSel.TieneMoralBaja())
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.BajaMoral);
    }

    if (pSel.TieneMoralAlta())
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.AltaMoral);
    }

    if (pSel.Camp_Fatigado || BarreraIntemperie.FatigaAlPersonaje(pSel)) // Barrera contra la Intemperie: Fatigado mientras la sostiene
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Fatigado);
    }

    if (pSel.EstaBendecido())
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Bendecido);
    }

    if (pSel.Camp_Avergonzado)
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Avergonzado);
    }

    if (ObituarioHomenajes.EstaAngustiado(pSel))
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.Angustiado);
    }

    if (KaleTavRituales.EstaMaldito(pSel))
    {
      CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania.MalditoKaleTav);
    }
  }

  // Cicatrices: fila debajo de la clase, cada marca con el tooltip de Cicatrices.
  private const int MaxMarcasCicatriz = 6;
  private const float TamanoMarcaCicatriz = 29f;
  private const float PasoMarcaCicatriz = 29f;
  private static readonly Color ColorMarcaCicatriz = new Color32(255, 132, 118, 255);
  private RectTransform contenedorCicatricesRetrato;

  private void RepresentarCicatricesRetrato()
  {
    if (txtClase == null)
    {
      return;
    }

    RectTransform clase = txtClase.rectTransform;
    if (contenedorCicatricesRetrato == null)
    {
      GameObject go = new GameObject("CicatricesRetrato", typeof(RectTransform), typeof(HorizontalLayoutGroup));
      contenedorCicatricesRetrato = go.GetComponent<RectTransform>();
      contenedorCicatricesRetrato.SetParent(clase.parent, false);
      contenedorCicatricesRetrato.anchorMin = clase.anchorMin;
      contenedorCicatricesRetrato.anchorMax = clase.anchorMax;
      contenedorCicatricesRetrato.pivot = new Vector2(0f, 0.5f);
      contenedorCicatricesRetrato.sizeDelta = new Vector2(
        TamanoMarcaCicatriz + MaxMarcasCicatriz * PasoMarcaCicatriz, TamanoMarcaCicatriz);
      HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
      layout.childAlignment = TextAnchor.MiddleLeft;
      layout.spacing = PasoMarcaCicatriz - TamanoMarcaCicatriz;
      layout.childControlWidth = false;
      layout.childControlHeight = false;
      layout.childForceExpandWidth = false;
      layout.childForceExpandHeight = false;
    }

    contenedorCicatricesRetrato.anchoredPosition = clase.anchoredPosition + new Vector2(-68f, -25f);

    contenedorCicatricesRetrato.SetAsLastSibling();
    for (int i = contenedorCicatricesRetrato.childCount - 1; i >= 0; i--)
    {
      GameObject marcaAnterior = contenedorCicatricesRetrato.GetChild(i).gameObject;
      marcaAnterior.SetActive(false);
      Destroy(marcaAnterior);
    }

    int cicatrices = pSel != null && !pSel.Camp_Muerto ? Mathf.Max(0, pSel.Camp_Cicatrices) : 0;
    contenedorCicatricesRetrato.gameObject.SetActive(cicatrices > 0);
    int marcas = Mathf.Min(cicatrices, MaxMarcasCicatriz);
    for (int i = 0; i < marcas; i++)
    {
      GameObject marca = new GameObject("Cicatriz", typeof(RectTransform), typeof(Image));
      RectTransform rect = marca.GetComponent<RectTransform>();
      rect.SetParent(contenedorCicatricesRetrato, false);
      rect.sizeDelta = new Vector2(TamanoMarcaCicatriz, TamanoMarcaCicatriz);
      UIEstadoPersonajeCamp estado = marca.AddComponent<UIEstadoPersonajeCamp>();
      estado.Representar(UIEstadoPersonajeCamp.TipoEstadoCampania.Cicatrices, pSel);
      Image imagen = marca.GetComponent<Image>();
      imagen.color = imagen.sprite != null ? ColorMarcaCicatriz : new Color32(190, 49, 40, 230);
      if (imagen.sprite != null)
      {
        Outline contorno = marca.AddComponent<Outline>();
        contorno.effectColor = new Color32(172, 42, 44, 255);
        contorno.effectDistance = new Vector2(1.35f, 1.35f);
      }
    }

    if (cicatrices > MaxMarcasCicatriz)
    {
      GameObject extra = new GameObject("CicatricesExtra", typeof(RectTransform), typeof(TextMeshProUGUI));
      RectTransform rect = extra.GetComponent<RectTransform>();
      rect.SetParent(contenedorCicatricesRetrato, false);
      rect.sizeDelta = new Vector2(TamanoMarcaCicatriz, TamanoMarcaCicatriz);
      TextMeshProUGUI texto = extra.GetComponent<TextMeshProUGUI>();
      texto.font = TipografiaInterfaz.Detalle;
      texto.text = "+" + (cicatrices - MaxMarcasCicatriz);
      texto.fontSize = 22f;
      texto.alignment = TextAlignmentOptions.Center;
      texto.color = new Color32(255, 148, 136, 255);
      texto.raycastTarget = false;
    }
  }

  private void LimpiarEstadosCampaniaSeleccionado()
  {
    iconoHeridaSeleccionada = null;
    if (EstadosContainer == null)
    {
      return;
    }

    for (int i = EstadosContainer.transform.childCount - 1; i >= 0; i--)
    {
      Destroy(EstadosContainer.transform.GetChild(i).gameObject);
    }
  }

  private UIEstadoPersonajeCamp CrearEstadoCampaniaSeleccionado(UIEstadoPersonajeCamp.TipoEstadoCampania tipoEstado)
  {
    if (EstadosContainer == null)
    {
      return null;
    }

    GameObject prefabEstado = ObtenerPrefabEstadoCampania();
    GameObject goEstado = prefabEstado != null
      ? Instantiate(prefabEstado, EstadosContainer.transform, false)
      : null;

    if (goEstado == null)
    {
      return null;
    }

    goEstado.transform.localScale = Vector3.one;

    UIEstadoPersonajeCamp estadoUI = goEstado.GetComponent<UIEstadoPersonajeCamp>();
    if (estadoUI == null)
    {
      estadoUI = goEstado.AddComponent<UIEstadoPersonajeCamp>();
    }

    estadoUI.Representar(tipoEstado, pSel);
    return estadoUI;
  }

  private GameObject ObtenerPrefabEstadoCampania()
  {
    if (prefabEstadoCampania != null)
    {
      return prefabEstadoCampania;
    }

    if (contenedorUIPersonajes == null)
    {
      return null;
    }

    foreach (Transform child in contenedorUIPersonajes.transform)
    {
      btnPersonaje btn = child.GetComponent<btnPersonaje>();
      if (btn == null)
      {
        continue;
      }

      prefabEstadoCampania = btn.ObtenerPrefabEstadoCampania();
      if (prefabEstadoCampania != null)
      {
        return prefabEstadoCampania;
      }
    }

    return null;
  }


  void RepresentarRasgos()
  {
    if (txtContenedorRasgos == null || pSel == null)
    {
      return;
    }

    if (!txtContenedorRasgos.TryGetComponent(out VerticalLayoutGroup lista))
    {
      txtContenedorRasgos.text = "";
      txtContenedorRasgos.enabled = false;
      Vector4 margen = txtContenedorRasgos.margin;
      lista = txtContenedorRasgos.gameObject.AddComponent<VerticalLayoutGroup>();
      lista.padding = new RectOffset(Mathf.RoundToInt(margen.x), Mathf.RoundToInt(margen.z), 0, 0);
      lista.childControlWidth = lista.childControlHeight = true;
      lista.childForceExpandHeight = false;
      lista.spacing = 12f;
    }

    int idioma = PersonajeTraitCatalog.ObtenerIdiomaActual();
    int cantidad = 0;
    foreach (int rasgoId in pSel.EnumerarRasgosActivos())
    {
      if (!PersonajeTraitCatalog.TryGet(rasgoId, out var rasgo)) continue;
      string nombre = rasgo.ObtenerNombre(idioma);
      if (string.IsNullOrWhiteSpace(nombre)) continue;

      if (cantidad == filasRasgos.Count)
        filasRasgos.Add(FilaRasgo.Crear(lista, cantidad > 0));

      filasRasgos[cantidad++].Representar(nombre, rasgo.ObtenerDescripcion(idioma), ColorRasgo(rasgoId));
    }

    for (int i = cantidad; i < filasRasgos.Count; i++)
      filasRasgos[i].gameObject.SetActive(false);
  }

  static Color32 ColorRasgo(int id) => id switch
  {
    TraitPesadillasRecurrentes or TraitCobarde or TraitDistraido or TraitIngenuo or TraitFlojo
      or TraitPesimista or TraitRudioso or TraitEndeble or TraitEnfermizo or TraitOdiaLaLluvia
      or TraitDesganado or TraitAlmaDebil or TraitTemeCorruptos or TraitTemeNomuertos
      or TraitTemeBestias or TraitTemeCriaturas or TraitTemeDemonios or TraitIndividualista
      or TraitEspirituNegativo or TraitTorpe or TraitFragil or TraitBajoPresion or TraitDespilfarrador
      or TraitPagano or TraitArrastrado or TraitDetestaBosqueArdiente or TraitDetestaPasoVientohelado
      or TraitDetestaNedukazal or TraitMinimoEsfuerzo or TraitHolgazan or TraitBeodo
      or TraitMalaReputacion or TraitHermitano or TraitTenaz or TraitContrato or TraitDesafortunado
      => new Color32(211, 153, 143, 255),

    TraitDulcesSuenos or TraitValiente or TraitAvispado or TraitInteligente or TraitIncansable
      or TraitOptimista or TraitCuidadoso or TraitResistente or TraitHombrosFirmes or TraitSano
      or TraitExperto or TraitOrganizado or TraitAlmaFuerte or TraitOdiaCorruptos or TraitOdiaNomuertos
      or TraitOdiaBestias or TraitOdiaCriaturas or TraitOdiaDemonios or TraitDuroDeMatar
      or TraitVengativo or TraitColaborativo or TraitPaciente or TraitEspirituAlegre or TraitCoordinado
      or TraitLoboSolitario or TraitTrabajoEnEquipo or TraitPuertasDeLaMuerte or TraitProtector
      or TraitAhorrista or TraitFeInquebrantable or TraitAventurero or TraitConoceBosqueArdiente
      or TraitConocePasoVientohelado or TraitConoceNedukazal or TraitEsforzado or TraitTrabajador
      or TraitConvincente or TraitBuenaReputacion or TraitCitadino or TraitEjemploASeguir
      or TraitFugaz or TraitTactico or TraitHerencia or TraitOdiaBandidos or TraitOdiaCorruptosFaccion
      or TraitOdiaCriaturasDelBosque or TraitOdiaCriaturasDelPaso or TraitOdiaEtereos or TraitOdiaKaleTav
      or TraitOdiaLobosDelBosque or TraitOdiaVagranilos or TraitOdiaVengadoresDeKadryn
      or TraitOdiaZarkil or TraitOdiaSubterraneos or TraitSuertudo
      => new Color32(166, 196, 151, 255),

    // Los efectos mixtos y los rasgos sin clasificar conservan el beige original.
    _ => new Color32(191, 183, 170, 255)
  };

  private sealed class FilaRasgo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
  {
    TextMeshProUGUI etiqueta;
    string descripcion;
    Color tono;
    bool sobreFila;

    public static FilaRasgo Crear(VerticalLayoutGroup lista, bool conSeparador)
    {
      var texto = VistaCampaniaUI.Texto(lista.transform, "Rasgo", 17f, Color.white);
      TipografiaInterfaz.Asignar(texto, TipografiaInterfaz.Datos);
      texto.raycastTarget = true;
      texto.textWrappingMode = TextWrappingModes.Normal;
      if (conSeparador)
      {
        var linea = VistaCampaniaUI.Rect(texto.transform, "Separador");
        linea.anchorMin = new Vector2(0, 1);
        linea.anchorMax = Vector2.one;
        linea.sizeDelta = new Vector2(-10, 1);
        linea.anchoredPosition = new Vector2(3, lista.spacing / 2);
        VistaCampaniaUI.Sólido(linea, new Color32(185, 153, 107, 90));

        var rombo = VistaCampaniaUI.Rect(linea, "Rombo");
        rombo.anchorMin = rombo.anchorMax = new Vector2(0, .5f);
        rombo.sizeDelta = new Vector2(3, 3);
        rombo.anchoredPosition = new Vector2(-5, 0);
        rombo.localRotation = Quaternion.Euler(0, 0, 45);
        VistaCampaniaUI.Sólido(rombo, new Color32(185, 153, 107, 170));
      }
      var fila = texto.gameObject.AddComponent<FilaRasgo>();
      fila.etiqueta = texto;
      return fila;
    }

    public void Representar(string nombre, string efecto, Color color)
    {
      gameObject.SetActive(true);
      etiqueta.text = nombre.ToUpperInvariant();
      descripcion = efecto;
      tono = color;
      if (sobreFila) Mostrar();
      else etiqueta.color = tono;
    }

    public void OnPointerEnter(PointerEventData datos) => Mostrar();
    public void OnPointerExit(PointerEventData datos) => Ocultar();
    private void OnDisable() => Ocultar();

    void Mostrar()
    {
      sobreFila = true;
      etiqueta.color = Color.Lerp(tono, Color.white, .25f);
      if (TooltipStats.Instance != null)
        TooltipStats.Instance.Mostrar(this, descripcion, EntradaPuntero.Posicion, estadoPersonaje: true);
    }

    void Ocultar()
    {
      if (!sobreFila) return;
      sobreFila = false;
      etiqueta.color = tono;
      if (TooltipStats.Instance != null) TooltipStats.Instance.OcultarDe(this);
    }
  }

  public Transform listaHab;
  public GameObject actionButtonPrefab;

  private static Transform BuscarHijoDirectoPorNombre(Transform padre, string nombre)
  {
    if (padre == null)
    {
      return null;
    }

    for (int i = 0; i < padre.childCount; i++)
    {
      Transform hijo = padre.GetChild(i);
      if (hijo != null && hijo.name == nombre)
      {
        return hijo;
      }
    }

    return null;
  }

  bool listaOcultaPorLibro;
  public void ActualizarListaHabilidades()
  {
    // La ficha usa los componentes para subir de nivel, pero dibuja sus propios iconos.
    // Evitar que cada botón oculto cree su realce, pin y círculos de AP.
    bool enLibro = UsaLibro;
    if (enLibro && listaHab.gameObject.activeSelf)
    {
      listaHab.gameObject.SetActive(false);
      listaOcultaPorLibro = true;
    }
    else if (!enLibro && listaOcultaPorLibro)
    {
      listaOcultaPorLibro = false;
      listaHab.gameObject.SetActive(true);
    }

    List<Habilidad> habilidadesIntrinsecas = new List<Habilidad>();
    List<Habilidad> habilidadesArma = new List<Habilidad>();
    List<Habilidad> habilidadesNormales = new List<Habilidad>();

    foreach (Habilidad habilidad in pSel.gameObject.GetComponents<Habilidad>())
    {
      //Habilidades que no se muestran
      if (habilidad is RetrasarTurno)
      {
        continue;
      }
      if (habilidad is AtaqueBasico)
      {
        continue;
      }

      if (EsHabilidadIntrinsecaCampania(habilidad))
      {
        habilidadesIntrinsecas.Add(habilidad);
      }
      else if (EsHabilidadDeArmaEquipada(habilidad))
      {
        habilidadesArma.Add(habilidad);
      }
      else
      {
        habilidadesNormales.Add(habilidad);
      }
    }

    if (enLibro && CoincidenHabilidadesLibro(habilidadesIntrinsecas, habilidadesArma, habilidadesNormales))
      return;

    LibroUI.Vaciar(listaHab);
    foreach (Habilidad habilidad in habilidadesIntrinsecas)
    {
      CrearBotonHabilidadPersonaje(habilidad, 0.9f);
    }

    foreach (Habilidad habilidad in habilidadesArma)
    {
      CrearBotonHabilidadPersonaje(habilidad, 0.9f);
    }

    foreach (Habilidad habilidad in habilidadesNormales)
    {
      CrearBotonHabilidadPersonaje(habilidad, 1f);
    }
  }

  bool CoincidenHabilidadesLibro(params List<Habilidad>[] grupos)
  {
    int indice = 0;
    foreach (var grupo in grupos)
    {
      foreach (var habilidad in grupo)
      {
        if (indice >= listaHab.childCount
          || !listaHab.GetChild(indice++).TryGetComponent<BotonHabilidad>(out var boton)
          || boton.HabilidadRepresentada != habilidad)
          return false;
      }
    }
    return indice == listaHab.childCount;
  }

  private void CrearBotonHabilidadPersonaje(Habilidad habilidad, float escala)
  {
    if (habilidad == null)
    {
      return;
    }

    habilidad.ActualizarDescripcion();

    GameObject actionButtonTransform = Instantiate(actionButtonPrefab, listaHab);
    actionButtonTransform.transform.localScale *= escala;
    BotonHabilidad habilidadBotonUI = actionButtonTransform.GetComponent<BotonHabilidad>();
    habilidadBotonUI.HabilidadRepresentada = habilidad;
    Transform subirNivel = BuscarHijoDirectoPorNombre(actionButtonTransform.transform, "-SubirNivel");

    if (subirNivel != null && pSel.NivelPuntoHabilidad > 0 && habilidadBotonUI.HabilidadRepresentada.NIVEL < 4 && habilidadBotonUI.HabilidadRepresentada.NIVEL > 0)
    {
      subirNivel.gameObject.SetActive(true);

      bool mostrarEspecializacion = habilidadBotonUI.HabilidadRepresentada.NIVEL == 3;
      if (subirNivel.childCount > 0)
      {
        subirNivel.GetChild(0).gameObject.SetActive(!mostrarEspecializacion);
      }
      if (subirNivel.childCount > 1)
      {
        subirNivel.GetChild(1).gameObject.SetActive(mostrarEspecializacion);
      }
    }
    else if (subirNivel != null)
    {
      subirNivel.gameObject.SetActive(false);
    }
    actionButtonTransform.GetComponent<BotonHabilidad>().scMenuPersonajes = this;
  }

  private bool EsHabilidadIntrinsecaCampania(Habilidad habilidad)
  {
    if (habilidad == null)
    {
      return false;
    }

    if (habilidad.NIVEL < 0)
    {
      return true;
    }

    if (pSel == null)
    {
      return false;
    }

    switch (pSel.IDClase)
    {
      case 1:
        return habilidad is REPRESENTACIONCorajeInquebrantable;
      case 2:
        return habilidad is REPRESENTACIONPasoCauteloso
          || habilidad is ImprovisarFlechas
          || habilidad is CorteDaga;
      case 3:
        return habilidad is REPRESENTACIONAlmaEndeble
          || habilidad is REPRESENTACIONFervorConjunto;
      case 4:
        return habilidad is REPRESENTACIONSueldo
          || habilidad is REPRESENTACIONSigiloso
          || habilidad is TiroBallestaDeMano;
      case 5:
        return habilidad is REPRESENTACIONSobrecarga
          || habilidad is AcumularEnergia;
      case 6:
        return habilidad is REPRESENTACIONPasoLigero
          || habilidad is REPRESENTACIONPosturaDemandante;
      case 7:
        return habilidad is REPRESENTACIONAlcanceDeAlabarda
          || habilidad is REPRESENTACIONArmaPesada;
      default:
        return false;
    }
  }

  private bool EsHabilidadDeArmaEquipada(Habilidad habilidad)
  {
    return habilidad != null
      && pSel != null
      && pSel.itemArma != null
      && habilidad.agregaDesdeArmaUI == pSel.itemArma;
  }

  public TextMeshProUGUI itemDesc;
  private bool ignorarClickIzquierdoPorClickDerechoEquipo;
  private float tiempoBloqueoClickDerechoEquipoHasta;

  public void OnClickCofre()
  {
    if (!scEquipo.goInventario.activeInHierarchy)
    {
      RuntimeAnalytics.TrackDesign("characters", "inventory_open", "backpack");
      scEquipo.MostrarInventario(5);
    }
    else { scEquipo.goInventario.SetActive(false); }


  }
  public void OnClickArma()
  {
    if (FueClickDerechoEnSlotEquipo())
    {
      OnRightClickArma();
      return;
    }

    if (DebeIgnorarClickSlotPorBloqueoDerecho())
    {
      return;
    }

    TooltipItems.Instance.HideTooltip();
    RuntimeAnalytics.TrackDesign("characters", "inventory_open", "weapon");
    AlternarInventarioDeEquipo(1);
  }
  public void OnClickArmadura()
  {
    if (FueClickDerechoEnSlotEquipo())
    {
      OnRightClickArmadura();
      return;
    }

    if (DebeIgnorarClickSlotPorBloqueoDerecho())
    {
      return;
    }

    TooltipItems.Instance.HideTooltip();
    RuntimeAnalytics.TrackDesign("characters", "inventory_open", "armor");
    AlternarInventarioDeEquipo(2);
  }


  public void OnHoverArma()
  {
    if (pSel.itemArma != null)
    {
      //itemDesc.text = pSel.itemArma.itemDescrpicion;
      Vector3 pos = EntradaPuntero.Posicion;
      string total = ItemTooltipFormatter.ConstruirTooltip(pSel.itemArma, true);
      TooltipItems.Instance.ShowTooltip(total, pos, pSel.itemArma);

    }
  }

  public void OnHoverArmadura()
  {
    if (pSel != null)
    {
      if (pSel.itemArmadura != null)
      {
        // itemDesc.text = pSel.itemArmadura.itemDescrpicion;
         Vector3 pos = EntradaPuntero.Posicion;
     string total = ItemTooltipFormatter.ConstruirTooltip(pSel.itemArmadura, true);
      TooltipItems.Instance.ShowTooltip(total, pos, pSel.itemArmadura);

      }
    }
  }


  public void OnClickAccesorio1()
  {
    if (FueClickDerechoEnSlotEquipo())
    {
      OnRightClickAccesorio1();
      return;
    }

    if (DebeIgnorarClickSlotPorBloqueoDerecho())
    {
      return;
    }

    TooltipItems.Instance.HideTooltip();
    RuntimeAnalytics.TrackDesign("characters", "inventory_open", "accessory_1");
    AlternarInventarioDeEquipo(3, accesorioSlot: 1);
  }

  public void OnHoverAccesorio1()
  {
    if (pSel.Accesorio1 != null)
    {
      //itemDesc.text = pSel.Accesorio1.itemDescrpicion;
      Vector3 pos = EntradaPuntero.Posicion;
      string total = ItemTooltipFormatter.ConstruirTooltip(pSel.Accesorio1, true);
      TooltipItems.Instance.ShowTooltip(total, pos, pSel.Accesorio1);

    }
  }

  public void OnClickAccesorio2()
  {
    if (FueClickDerechoEnSlotEquipo())
    {
      OnRightClickAccesorio2();
      return;
    }

    if (DebeIgnorarClickSlotPorBloqueoDerecho())
    {
      return;
    }

    TooltipItems.Instance.HideTooltip();
    RuntimeAnalytics.TrackDesign("characters", "inventory_open", "accessory_2");
    AlternarInventarioDeEquipo(3, accesorioSlot: 2);
  }

  public void OnHoverAccesorio2()
  {
    if (pSel.Accesorio2 != null)
    {
      //itemDesc.text = pSel.Accesorio2.itemDescrpicion;
      Vector3 pos = EntradaPuntero.Posicion;
      string total = ItemTooltipFormatter.ConstruirTooltip(pSel.Accesorio2, true);
      TooltipItems.Instance.ShowTooltip(total, pos, pSel.Accesorio2);

    }
  }


  public void OnClickConsumible1()
  {
    if (FueClickDerechoEnSlotEquipo())
    {
      OnRightClickConsumible1();
      return;
    }

    if (DebeIgnorarClickSlotPorBloqueoDerecho())
    {
      return;
    }

    TooltipItems.Instance.HideTooltip();
    RuntimeAnalytics.TrackDesign("characters", "inventory_open", "consumable_1");
    AlternarInventarioDeEquipo(4, consumibleSlot: 1);
  }

  public void OnHoverConsumible1()
  {
    if (pSel.Consumible1 != null)
    {
      //itemDesc.text = pSel.Consumible1.itemDescrpicion;
        Vector3 pos = EntradaPuntero.Posicion;
     string total = ItemTooltipFormatter.ConstruirTooltip(pSel.Consumible1, true);
      TooltipItems.Instance.ShowTooltip(total, pos, pSel.Consumible1);

    }
  }

  public void OnClickConsumible2()
  {
    if (FueClickDerechoEnSlotEquipo())
    {
      OnRightClickConsumible2();
      return;
    }

    if (DebeIgnorarClickSlotPorBloqueoDerecho())
    {
      return;
    }

    TooltipItems.Instance.HideTooltip();
    RuntimeAnalytics.TrackDesign("characters", "inventory_open", "consumable_2");
    AlternarInventarioDeEquipo(4, consumibleSlot: 2);
  }

  public void OnHoverConsumible2()
  {
    if (pSel.Consumible2 != null)
    {
      //itemDesc.text = pSel.Consumible2.itemDescrpicion;
      Vector3 pos = EntradaPuntero.Posicion;
     string total = ItemTooltipFormatter.ConstruirTooltip(pSel.Consumible2, true);
      TooltipItems.Instance.ShowTooltip(total, pos, pSel.Consumible2);

    }
  }

  public void RegistrarClickDerechoEnSlotEquipo()
  {
    ignorarClickIzquierdoPorClickDerechoEquipo = true;
    tiempoBloqueoClickDerechoEquipoHasta = Time.unscaledTime + 0.25f;
  }

  public void LimpiarBloqueoClickDerechoEnSlotEquipo()
  {
    StartCoroutine(LimpiarBloqueoClickDerechoEnSlotEquipoDelay());
  }

  private IEnumerator LimpiarBloqueoClickDerechoEnSlotEquipoDelay()
  {
    yield return null;
    ignorarClickIzquierdoPorClickDerechoEquipo = false;
    tiempoBloqueoClickDerechoEquipoHasta = 0f;
  }

  private bool DebeIgnorarClickSlotPorBloqueoDerecho()
  {
    if (!ignorarClickIzquierdoPorClickDerechoEquipo)
    {
      return false;
    }

    if (Time.unscaledTime > tiempoBloqueoClickDerechoEquipoHasta)
    {
      ignorarClickIzquierdoPorClickDerechoEquipo = false;
      tiempoBloqueoClickDerechoEquipoHasta = 0f;
      return false;
    }

    return true;
  }

  private static bool FueClickDerechoEnSlotEquipo()
  {
    return EntradaPuntero.GetMouseButton(1) || EntradaPuntero.GetMouseButtonUp(1);
  }

  private void AbrirInventarioDeEquipo(int tipo)
  {
    if (scEquipo == null)
    {
      return;
    }

    scEquipo.MostrarInventario(tipo);
  }

  private void AlternarInventarioDeEquipo(int tipo, int accesorioSlot = 0, int consumibleSlot = 0)
  {
    if (scEquipo == null || scEquipo.goInventario == null)
    {
      return;
    }

    bool mismoTipo = scEquipo.TipoInventarioAbierto == tipo;
    bool mismoAccesorio = tipo != 3 || scEquipo.accesorioACambiar == accesorioSlot;
    bool mismoConsumible = tipo != 4 || scEquipo.consumibleACambiar == consumibleSlot;

    if (scEquipo.goInventario.activeInHierarchy && mismoTipo && mismoAccesorio && mismoConsumible)
    {
      scEquipo.CerrarInventario();
      return;
    }

    if (tipo == 3 && accesorioSlot > 0)
    {
      scEquipo.accesorioACambiar = accesorioSlot;
    }

    if (tipo == 4 && consumibleSlot > 0)
    {
      scEquipo.consumibleACambiar = consumibleSlot;
    }

    AbrirInventarioDeEquipo(tipo);
  }

  private void RefrescarInventarioDeEquipoSiEstaAbierto(int tipo)
  {
    if (scEquipo != null && scEquipo.goInventario != null && scEquipo.goInventario.activeInHierarchy)
    {
      scEquipo.MostrarInventario(tipo);
    }
  }

  private void AgregarAlInventarioSiHaceFalta(GameObject itemGO)
  {
    if (itemGO == null || scEquipo == null)
    {
      return;
    }

    if (!scEquipo.listInventario.Contains(itemGO))
    {
      scEquipo.listInventario.Add(itemGO);
    }
  }

  public Item ObtenerItemEquipadoQueReemplazaria(Item nuevoItem)
  {
    Personaje dueno;
    return ObtenerItemEquipadoQueReemplazaria(nuevoItem, out dueno);
  }

  // Item contra el que se compara "nuevoItem" y personaje que lo lleva. Usa al personaje elegido si puede usar el item;
  // si no, al de mayor nivel entre los que si pueden y tienen algo equipado en ese espacio.
  public Item ObtenerItemEquipadoQueReemplazaria(Item nuevoItem, out Personaje dueno)
  {
    dueno = null;
    if (nuevoItem == null)
    {
      return null;
    }

    if (pSel != null && PuedeCompararCon(nuevoItem, pSel))
    {
      dueno = pSel;
      return ItemEquipadoEnEspacio(nuevoItem, pSel);
    }

    Personaje mejor = null;
    Item mejorItem = null;
    foreach (Personaje p in listaPersonajes)
    {
      if (p == null || p == pSel || p.Camp_Muerto || !PuedeCompararCon(nuevoItem, p))
      {
        continue;
      }

      Item equipado = ItemEquipadoEnEspacio(nuevoItem, p);
      if (equipado == null)
      {
        continue;
      }

      if (mejor == null || p.fNivelActual > mejor.fNivelActual)
      {
        mejor = p;
        mejorItem = equipado;
      }
    }

    dueno = mejor;
    return mejorItem;
  }

  // Clase permitida y requisitos de atributos cumplidos (consumibles: solo la clase).
  private static bool PuedeCompararCon(Item item, Personaje p)
  {
    if (item == null || p == null || !item.PuedeUsarClase(p.IDClase))
    {
      return false;
    }

    Arma arma = item as Arma;
    if (arma != null) { return arma.requisitoAgi <= p.iAgi && arma.requisitoFue <= p.iFuerza && arma.requisitoPoder <= p.iPoder; }
    Armadura armadura = item as Armadura;
    if (armadura != null) { return armadura.requisitoAgi <= p.iAgi && armadura.requisitoFue <= p.iFuerza && armadura.requisitoPoder <= p.iPoder; }
    Accesorio accesorio = item as Accesorio;
    if (accesorio != null) { return accesorio.requisitoAgi <= p.iAgi && accesorio.requisitoFue <= p.iFuerza && accesorio.requisitoPoder <= p.iPoder; }
    return item is Consumible;
  }

  private Item ItemEquipadoEnEspacio(Item item, Personaje p)
  {
    if (item is Arma) { return p.itemArma; }
    if (item is Armadura) { return p.itemArmadura; }
    if (item is Accesorio) { return scEquipo != null && scEquipo.accesorioACambiar == 2 ? p.Accesorio2 : p.Accesorio1; }
    if (item is Consumible) { return scEquipo != null && scEquipo.consumibleACambiar == 2 ? p.Consumible2 : p.Consumible1; }
    return null;
  }

  public bool EquiparArmaDesdeInventario(Arma nuevaArma)
  {
    if (nuevaArma == null || pSel == null)
    {
      return false;
    }

    if (!nuevaArma.PuedeUsarClase(pSel.IDClase)) { return false; }
    if (nuevaArma.requisitoAgi > pSel.iAgi) { return false; }
    if (nuevaArma.requisitoFue > pSel.iFuerza) { return false; }
    if (nuevaArma.requisitoPoder > pSel.iPoder) { return false; }

    Arma armaAnterior = pSel.itemArma;
    if (armaAnterior != null)
    {
      pSel.QuitarArma(armaAnterior);
      AgregarAlInventarioSiHaceFalta(armaAnterior.gameObject);
    }

    pSel.itemArma = nuevaArma;
    scEquipo.listInventario.Remove(nuevaArma.gameObject);
    SonidoInterfaz.Pedir("Equipar");
    return true;
  }

  public bool EquiparArmaduraDesdeInventario(Armadura nuevaArmadura)
  {
    if (nuevaArmadura == null || pSel == null)
    {
      return false;
    }

    if (!nuevaArmadura.PuedeUsarClase(pSel.IDClase)) { return false; }
    if (nuevaArmadura.requisitoAgi > pSel.iAgi) { return false; }
    if (nuevaArmadura.requisitoFue > pSel.iFuerza) { return false; }
    if (nuevaArmadura.requisitoPoder > pSel.iPoder) { return false; }

    Armadura armaduraAnterior = pSel.itemArmadura;
    if (armaduraAnterior != null)
    {
      pSel.QuitarArmadura(armaduraAnterior);
      AgregarAlInventarioSiHaceFalta(armaduraAnterior.gameObject);
    }

    pSel.itemArmadura = nuevaArmadura;
    scEquipo.listInventario.Remove(nuevaArmadura.gameObject);
    SonidoInterfaz.Pedir("Equipar");
    return true;
  }

  public bool EquiparAccesorioDesdeInventario(Accesorio nuevoAccesorio)
  {
    if (nuevoAccesorio == null || pSel == null)
    {
      return false;
    }

    if (!nuevoAccesorio.PuedeUsarClase(pSel.IDClase)) { return false; }
    if (nuevoAccesorio.requisitoAgi > pSel.iAgi) { return false; }
    if (nuevoAccesorio.requisitoFue > pSel.iFuerza) { return false; }
    if (nuevoAccesorio.requisitoPoder > pSel.iPoder) { return false; }

    bool cambiarSlot2 = scEquipo != null && scEquipo.accesorioACambiar == 2;
    if (cambiarSlot2)
    {
      Accesorio accesorioAnterior = pSel.Accesorio2;
      if (accesorioAnterior != null)
      {
        pSel.QuitarAccesorio2(accesorioAnterior);
        AgregarAlInventarioSiHaceFalta(accesorioAnterior.gameObject);
      }

      pSel.Accesorio2 = nuevoAccesorio;
    }
    else
    {
      Accesorio accesorioAnterior = pSel.Accesorio1;
      if (accesorioAnterior != null)
      {
        pSel.QuitarAccesorio1(accesorioAnterior);
        AgregarAlInventarioSiHaceFalta(accesorioAnterior.gameObject);
      }

      pSel.Accesorio1 = nuevoAccesorio;
    }

    scEquipo.listInventario.Remove(nuevoAccesorio.gameObject);
    SonidoInterfaz.Pedir("Equipar");
    return true;
  }

  public bool EquiparConsumibleDesdeInventario(Consumible nuevoConsumible)
  {
    if (nuevoConsumible == null || pSel == null)
    {
      return false;
    }

    if (!nuevoConsumible.PuedeUsarClase(pSel.IDClase)) { return false; }
    bool cambiarSlot2 = scEquipo != null && scEquipo.consumibleACambiar == 2;
    if (cambiarSlot2)
    {
      Consumible consumibleAnterior = pSel.Consumible2;
      if (consumibleAnterior != null)
      {
        pSel.QuitarConsumible2(consumibleAnterior);
        AgregarAlInventarioSiHaceFalta(consumibleAnterior.gameObject);
      }

      pSel.Consumible2 = nuevoConsumible;
    }
    else
    {
      Consumible consumibleAnterior = pSel.Consumible1;
      if (consumibleAnterior != null)
      {
        pSel.QuitarConsumible1(consumibleAnterior);
        AgregarAlInventarioSiHaceFalta(consumibleAnterior.gameObject);
      }

      pSel.Consumible1 = nuevoConsumible;
    }

    scEquipo.listInventario.Remove(nuevoConsumible.gameObject);
    SonidoInterfaz.Pedir("Equipar");
    return true;
  }

  public void OnRightClickArma()
  {
    TooltipItems.Instance.HideTooltip();
    if (pSel == null || pSel.itemArma == null)
    {
      return;
    }

    Arma armaAQuitar = pSel.itemArma;
    pSel.QuitarArma(armaAQuitar);
    AgregarAlInventarioSiHaceFalta(armaAQuitar.gameObject);
    SonidoInterfaz.Pedir("QuitarEquipo");
    RefrescarInventarioDeEquipoSiEstaAbierto(1);
    Invoke("ActualizarInfo", 0.05f);
  }

  public void OnRightClickArmadura()
  {
    TooltipItems.Instance.HideTooltip();
    if (pSel == null || pSel.itemArmadura == null)
    {
      return;
    }

    Armadura armaduraAQuitar = pSel.itemArmadura;
    pSel.QuitarArmadura(armaduraAQuitar);
    AgregarAlInventarioSiHaceFalta(armaduraAQuitar.gameObject);
    SonidoInterfaz.Pedir("QuitarEquipo");
    RefrescarInventarioDeEquipoSiEstaAbierto(2);
    Invoke("ActualizarInfo", 0.05f);
  }

  public void OnRightClickAccesorio1()
  {
    TooltipItems.Instance.HideTooltip();
    if (pSel == null || pSel.Accesorio1 == null)
    {
      return;
    }

    Accesorio accesorioAQuitar = pSel.Accesorio1;
    pSel.QuitarAccesorio1(accesorioAQuitar);
    AgregarAlInventarioSiHaceFalta(accesorioAQuitar.gameObject);
    SonidoInterfaz.Pedir("QuitarEquipo");
    RefrescarInventarioDeEquipoSiEstaAbierto(3);
    Invoke("ActualizarInfo", 0.05f);
  }

  public void OnRightClickAccesorio2()
  {
    TooltipItems.Instance.HideTooltip();
    if (pSel == null || pSel.Accesorio2 == null)
    {
      return;
    }

    Accesorio accesorioAQuitar = pSel.Accesorio2;
    pSel.QuitarAccesorio2(accesorioAQuitar);
    AgregarAlInventarioSiHaceFalta(accesorioAQuitar.gameObject);
    SonidoInterfaz.Pedir("QuitarEquipo");
    RefrescarInventarioDeEquipoSiEstaAbierto(3);
    Invoke("ActualizarInfo", 0.05f);
  }

  public void OnRightClickConsumible1()
  {
    TooltipItems.Instance.HideTooltip();
    if (pSel == null || pSel.Consumible1 == null)
    {
      return;
    }

    Consumible consumibleAQuitar = pSel.Consumible1;
    pSel.QuitarConsumible1(consumibleAQuitar);
    AgregarAlInventarioSiHaceFalta(consumibleAQuitar.gameObject);
    SonidoInterfaz.Pedir("QuitarEquipo");
    RefrescarInventarioDeEquipoSiEstaAbierto(4);
    Invoke("ActualizarInfo", 0.05f);
  }

  public void OnRightClickConsumible2()
  {
    TooltipItems.Instance.HideTooltip();
    if (pSel == null || pSel.Consumible2 == null)
    {
      return;
    }

    Consumible consumibleAQuitar = pSel.Consumible2;
    pSel.QuitarConsumible2(consumibleAQuitar);
    AgregarAlInventarioSiHaceFalta(consumibleAQuitar.gameObject);
    SonidoInterfaz.Pedir("QuitarEquipo");
    RefrescarInventarioDeEquipoSiEstaAbierto(4);
    Invoke("ActualizarInfo", 0.05f);
  }

  [SerializeField] GameObject SubirNivelAtributo;
  [SerializeField] GameObject SubirNivelTS;
  [SerializeField] GameObject SubirNivelHabilidad;
  [SerializeField] GameObject HabilidadBaseNueva;
  [SerializeField] Transform ListaElegirHabilidad;

  public List<Habilidad> poolSortear;
  GameObject contenedorOfertasLibro;

  public bool yaTiroHabRand = false;
  Personaje dueñoOfertasNivel;
  internal bool OfertasDeNivelPreparadas(Personaje p) => p && dueñoOfertasNivel==p && yaTiroHabRand;

  public void LimpiarComponentesHab()
  {
    if (contenedorOfertasLibro != null)
    {
      Destroy(contenedorOfertasLibro);
      contenedorOfertasLibro = null;
    }
    // Remover todos los componentes de tipo Habilidad de ListaElegirHabilidad
    foreach (var habilidad in ListaElegirHabilidad.GetComponents<Habilidad>())
    {
      Destroy(habilidad);
    }
    poolSortear.Clear();
  }
  public void notHoverItem()
  { 
     TooltipItems.Instance.HideTooltip();

  }
  void ActualizarInfoNivel()
  {
    if (!pSel) return;
    bool enLibro = UsaLibro;
    if (pSel.NivelPuntoAtributo > 0)
    {
      SubirNivelAtributo.SetActive(true);

    }
    else { SubirNivelAtributo.SetActive(false); }

    if (pSel.NivelPuntoTS > 0)
    {
      SubirNivelTS.SetActive(true);

    }
    else { SubirNivelTS.SetActive(false); }

    if (pSel.NivelPuntoHabilidad > 0)
    {
      SubirNivelHabilidad.SetActive(true);

    }
    else { SubirNivelHabilidad.SetActive(false); }

    if (pSel.NivelPuntoHabilidad > 0 && !enLibro)
    {
      HabilidadBaseNueva.SetActive(false);
      yaTiroHabRand = false;
      return;
    }

    //Habilidad Base Nueva
    if (pSel.NivelNuevaHabilidadBase > 0)
    {
      if (!yaTiroHabRand || (enLibro && dueñoOfertasNivel != pSel))
      {
        yaTiroHabRand = true;
        dueñoOfertasNivel = enLibro ? pSel : null;
        HabilidadBaseNueva.SetActive(!enLibro);
        foreach (Transform buttonTransform in ListaElegirHabilidad)//Esto remueve los botones anteriores antes de recalcular que botones corresponden
        {
          Destroy(buttonTransform.gameObject);
        }
        LimpiarComponentesHab();
        GameObject contenedorOfertas = ListaElegirHabilidad.gameObject;
        if (enLibro)
        {
          // El panel anterior queda oculto. Awake carga metadatos e iconos en un objeto sin UI.
          contenedorOfertasLibro = new GameObject("Ofertas de nivel del Gran Libro");
          contenedorOfertas = contenedorOfertasLibro;
        }

        if (pSel.IDClase == 1) //Caballero
        {

          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONAcorazado>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONAcorazado>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<GritoMotivador>() == null)
          {
            contenedorOfertas.AddComponent<GritoMotivador>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<CorteHorizontal>() == null)
          {
            contenedorOfertas.AddComponent<CorteHorizontal>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<PrimerosAuxilios>() == null)
          {
            contenedorOfertas.AddComponent<PrimerosAuxilios>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<REPRESENTACIONDeterminacion>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONDeterminacion>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<Partir>() == null)
          {
            contenedorOfertas.AddComponent<Partir>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<PosturaDefensiva>() == null)
          {
            contenedorOfertas.AddComponent<PosturaDefensiva>();
          }
          if (pSel.Habilidad_8 == 0 && pSel.GetComponent<SiguesTu>() == null)
          {
            contenedorOfertas.AddComponent<SiguesTu>();
          }
        }
        if (pSel.IDClase == 2) //Explorador
        {

          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONVistaLejana>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONVistaLejana>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<REPRESENTACIONAcrobatico>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONAcrobatico>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<MarcarPresa>() == null)
          {
            contenedorOfertas.AddComponent<MarcarPresa>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<DisparoPotente>() == null)
          {
            contenedorOfertas.AddComponent<DisparoPotente>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<Vigilancia>() == null)
          {
            contenedorOfertas.AddComponent<Vigilancia>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<Acechar>() == null)
          {
            contenedorOfertas.AddComponent<Acechar>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<Fogata>() == null)
          {
            contenedorOfertas.AddComponent<Fogata>();
          }
          //Explorador tiene una menos por la de crear flechas que es intrinseca.
        }
        if (pSel.IDClase == 3) //Purificadora
        {
          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONAuraSagrada>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONAuraSagrada>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<REPRESENTACIONEcosDivinos>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONEcosDivinos>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<Enmendar>() == null)
          {
            contenedorOfertas.AddComponent<Enmendar>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<LuzCegadora>() == null)
          {
            contenedorOfertas.AddComponent<LuzCegadora>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<PilaresDeLuz>() == null)
          {
            contenedorOfertas.AddComponent<PilaresDeLuz>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<SalmoPurificador>() == null)
          {
            contenedorOfertas.AddComponent<SalmoPurificador>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<LlamaDivina>() == null)
          {
            contenedorOfertas.AddComponent<LlamaDivina>();
          }
          if (pSel.Habilidad_8 == 0 && pSel.GetComponent<CastigaraLosMalvados>() == null)
          {
            contenedorOfertas.AddComponent<CastigaraLosMalvados>();
          }
        }
        if (pSel.IDClase == 4) //Acechador
        {
          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONMaestriaBallesta>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONMaestriaBallesta>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<REPRESENTACIONMaestriaEspadaCorta>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONMaestriaEspadaCorta>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<DisparoEnvenenado>() == null)
          {
            contenedorOfertas.AddComponent<DisparoEnvenenado>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<CorteIncapacitante>() == null)
          {
            contenedorOfertas.AddComponent<CorteIncapacitante>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<BombaDeHumo>() == null)
          {
            contenedorOfertas.AddComponent<BombaDeHumo>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<Asesinar>() == null)
          {
            contenedorOfertas.AddComponent<Asesinar>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<Distraer>() == null)
          {
            contenedorOfertas.AddComponent<Distraer>();
          }
          if (pSel.Habilidad_8 == 0 && pSel.GetComponent<ArrojarAbrojos>() == null)
          {
            contenedorOfertas.AddComponent<ArrojarAbrojos>();
          }
        }
        if (pSel.IDClase == 5) //Canalizador
        {
          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONAcumulacionProtegida>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONAcumulacionProtegida>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<DescargaDePoder>() == null)
          {
            contenedorOfertas.AddComponent<DescargaDePoder>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<Instatransporte>() == null)
          {
            contenedorOfertas.AddComponent<Instatransporte>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<AcumulacionInestable>() == null)
          {
            contenedorOfertas.AddComponent<AcumulacionInestable>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<HojaDeEnergia>() == null)
          {
            contenedorOfertas.AddComponent<HojaDeEnergia>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<EscudoEnergetico>() == null)
          {
            contenedorOfertas.AddComponent<EscudoEnergetico>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<SifonArcano>() == null)
          {
            contenedorOfertas.AddComponent<SifonArcano>();
          }
          if (pSel.Habilidad_8 == 0 && pSel.GetComponent<REPRESENTACIONExcesoDePoder>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONExcesoDePoder>();
          }

        }
        if (pSel.IDClase == 6) //Duelista
        {
          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONAtaquesReveladores>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONAtaquesReveladores>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<REPRESENTACIONEvasionMaestra>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONEvasionMaestra>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<CargaDeEstoque>() == null)
          {
            contenedorOfertas.AddComponent<CargaDeEstoque>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<Riposte>() == null)
          {
            contenedorOfertas.AddComponent<Riposte>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<AFondo>() == null)
          {
            contenedorOfertas.AddComponent<AFondo>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<EnGarde>() == null)
          {
            contenedorOfertas.AddComponent<EnGarde>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<PuntaHiriente>() == null)
          {
            contenedorOfertas.AddComponent<PuntaHiriente>();
          }
          if (pSel.Habilidad_8 == 0 && pSel.GetComponent<RecuperarAire>() == null)
          {
            contenedorOfertas.AddComponent<RecuperarAire>();
          }
        }
        if (pSel.IDClase == 7) //Alabardero
        {
          if (pSel.Habilidad_1 == 0 && pSel.GetComponent<REPRESENTACIONPosicionFirme>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONPosicionFirme>();
          }
          if (pSel.Habilidad_2 == 0 && pSel.GetComponent<REPRESENTACIONAtaquesEnLinea>() == null)
          {
            contenedorOfertas.AddComponent<REPRESENTACIONAtaquesEnLinea>();
          }
          if (pSel.Habilidad_3 == 0 && pSel.GetComponent<Gancho>() == null)
          {
            contenedorOfertas.AddComponent<Gancho>();
          }
          if (pSel.Habilidad_4 == 0 && pSel.GetComponent<ZonaDeControl>() == null)
          {
            contenedorOfertas.AddComponent<ZonaDeControl>();
          }
          if (pSel.Habilidad_5 == 0 && pSel.GetComponent<GolpeDeAsta>() == null)
          {
            contenedorOfertas.AddComponent<GolpeDeAsta>();
          }
          if (pSel.Habilidad_6 == 0 && pSel.GetComponent<Fanfarronear>() == null)
          {
            contenedorOfertas.AddComponent<Fanfarronear>();
          }
          if (pSel.Habilidad_7 == 0 && pSel.GetComponent<PasoAlCostado>() == null)
          {
            contenedorOfertas.AddComponent<PasoAlCostado>();
          }
          if (pSel.Habilidad_8 == 0 && pSel.GetComponent<Ruptura>() == null)
          {
            contenedorOfertas.AddComponent<Ruptura>();
          }
          if (pSel.Habilidad_9 == 0 && pSel.GetComponent<Coordinar>() == null)
          {
            contenedorOfertas.AddComponent<Coordinar>();
          }
        }



        Habilidad[] candidatas = contenedorOfertas.GetComponents<Habilidad>();
        if (enLibro)
        {
          // Son previsualizaciones: no ejecutar Start ni dejar invocaciones de combate pendientes.
          foreach (Habilidad habilidad in candidatas) habilidad.CancelInvoke();
          contenedorOfertas.SetActive(false);
          contenedorOfertas.transform.SetParent(transform, false);
        }
        poolSortear.AddRange(candidatas);
        if (poolSortear.Count == 0)
        {
          HabilidadBaseNueva.SetActive(false);
          yaTiroHabRand = enLibro;
          if (enLibro && libro) libro.NuevasListas();
          return;
        }
        // Verificar si hay más de 3 habilidades en la lista
        if (poolSortear.Count > 3)
        {
          // Crear una instancia de Random
          System.Random random = new System.Random();

          // Crear una nueva lista que contendrá las habilidades seleccionadas al azar
          List<Habilidad> habilidadesSeleccionadas = new List<Habilidad>();

          // Seleccionar 3 elementos al azar
          for (int i = 0; i < 3; i++)
          {
            int indexAleatorio =random.Next(poolSortear.Count);
            habilidadesSeleccionadas.Add(poolSortear[indexAleatorio]);
            poolSortear.RemoveAt(indexAleatorio); // Eliminar el elemento seleccionado de la lista original
          }

          // Asignar la lista de habilidades seleccionadas de vuelta a poolSortear
          poolSortear = habilidadesSeleccionadas;
        }

        foreach (Habilidad habilidad in poolSortear)
        {
          GameObject actionButtonTransform = Instantiate(actionButtonPrefab, ListaElegirHabilidad);
          BotonHabilidad habilidadBotonUI = actionButtonTransform.GetComponent<BotonHabilidad>();
          habilidadBotonUI.HabilidadRepresentada = habilidad;
          Transform seleccionarNueva = BuscarHijoDirectoPorNombre(actionButtonTransform.transform, "-SeleccionarNueva");
          if (seleccionarNueva != null)
          {
            seleccionarNueva.gameObject.SetActive(true);
          }

        }
        if (enLibro && libro) libro.NuevasListas();
      }
    }
    else { HabilidadBaseNueva.SetActive(false); }
  }

  public void SubirAtributo(int i)
  {
    string atributoAnalytics = null;
    if (i == 1)//1-Fuerza
    {
      pSel.iFuerza++;
      pSel.NivelPuntoAtributo--;
      ActualizarInfo();
      atributoAnalytics = "fuerza";
    }
    if (i == 2)//2-Agiliadd
    {
      pSel.iAgi++;
      pSel.NivelPuntoAtributo--;
      ActualizarInfo();
      atributoAnalytics = "agilidad";
    }
    if (i == 3)//3-Poder
    {
      pSel.iPoder++;
      pSel.NivelPuntoAtributo--;
      ActualizarInfo();
      atributoAnalytics = "poder";
    }

    if (!string.IsNullOrEmpty(atributoAnalytics))
    {
      RuntimeAnalytics.TrackDesign("characters", "stat_up", atributoAnalytics);
    }

    if (CampaignManager.Instance.scTutorialManager.tutorialActivo) { CampaignManager.Instance.scTutorialManager.SiguientePaso(); }

  }

  public void SubirTiradaSalvacion(int i)
  {
    string tsAnalytics = null;
    if (i == 1)//1-Fuerza
    {
      pSel.iTSFortaleza++;
      pSel.NivelPuntoTS--;
      ActualizarInfo();
      tsAnalytics = "fortaleza";
    }
    if (i == 2)//2-Agiliadd
    {
      pSel.iTSReflejo++;
      pSel.NivelPuntoTS--;
      ActualizarInfo();
      tsAnalytics = "reflejos";
    }
    if (i == 3)//3-Poder
    {
      pSel.iTSMental++;
      pSel.NivelPuntoTS--;
      ActualizarInfo();
      tsAnalytics = "mental";
    }

    if (!string.IsNullOrEmpty(tsAnalytics))
    {
      RuntimeAnalytics.TrackDesign("characters", "save_up", tsAnalytics);
    }

  }


  public void subirNivel()
  {
    pSel.RecibirExperiencia(100);

    ActualizarInfo();

  }

  public GameObject btnPos1;
  public GameObject btnPos2;
  public GameObject btnPos3;

  public void SelPos(int pos)
  {
    // Restablecer el tamaño de todos los botones a su escala original
    btnPos1.GetComponent<Image>().rectTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
    btnPos2.GetComponent<Image>().rectTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
    btnPos3.GetComponent<Image>().rectTransform.localScale = new Vector3(0.4f, 0.4f, 1f);

    // Aumentar el tamaño del botón seleccionado en un 25%
    switch (pos)
    {
      case 1:
        btnPos1.GetComponent<Image>().rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
        break;
      case 2:
        btnPos2.GetComponent<Image>().rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
        break;
      case 3:
        btnPos3.GetComponent<Image>().rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
        break;
    }

    pSel.iPuestoDeseado = pos;

  }

  void ForzarRebuildInmediato()
  {
    Canvas.ForceUpdateCanvases();

    RectTransform root = transform as RectTransform;
    if (root != null)
      LayoutRebuilder.ForceRebuildLayoutImmediate(root);

    if (contenedorUIPersonajes != null)
    {
      RectTransform rtLista = contenedorUIPersonajes.transform as RectTransform;
      if (rtLista != null)
        LayoutRebuilder.ForceRebuildLayoutImmediate(rtLista);
    }

    if (listaHab != null)
    {
      RectTransform rtHab = listaHab as RectTransform;
      if (rtHab != null)
        LayoutRebuilder.ForceRebuildLayoutImmediate(rtHab);
    }

    Canvas.ForceUpdateCanvases();
  }


  private static Sprite ObtenerIlustracionFicha(Personaje personaje)
  {
    int indice = personaje.indiceAparienciaAlternativa;
    if (indice != Personaje.IndiceAparienciaBase && indice != 0)
      return personaje.spRetrato;

    string clase = personaje.IDClase switch
    {
      1 => "Caballero",
      2 => "Explorador",
      3 => "Purificadora",
      4 => "Acechador",
      5 => "Canalizador",
      6 => "Duelista",
      7 => "Alabardero",
      _ => null
    };
    if (clase == null) return personaje.spRetrato;

    int variante = indice == Personaje.IndiceAparienciaBase ? 1 : 2;
    Sprite ficha = Resources.Load<Sprite>($"Visual/Ficha{clase}{variante}");
    return ficha != null ? ficha : personaje.spRetrato;
  }
}



