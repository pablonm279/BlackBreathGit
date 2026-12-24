using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Elegir objetivo en combate sin mover el cursor: mientras se apunta una habilidad, cada objetivo posible muestra
// encima un boton del mando (cruceta ↑ → ↓ ←, y RB + cruceta para el 5.º al 8.º). La primera pulsacion lleva el
// cursor a ese objetivo (se ve la probabilidad de golpe, como al pasar el mouse); la segunda, o A, lo confirma.
// Al repetir la dirección se confirma la unidad asignada, incluso si se mueve su imagen.
[DefaultExecutionOrder(-9000)]
public sealed class ObjetivosMandoBatalla : MonoBehaviour
{
  private const int MaximoObjetivos = 8;
  private const float LadoReferencia1080p = 34f;

  private static readonly GlifoMando[] Glifos =
  {
    GlifoMando.CrucetaArriba, GlifoMando.CrucetaDerecha, GlifoMando.CrucetaAbajo, GlifoMando.CrucetaIzquierda,
    GlifoMando.HombroDerCrucetaArriba, GlifoMando.HombroDerCrucetaDerecha, GlifoMando.HombroDerCrucetaAbajo,
    GlifoMando.HombroDerCrucetaIzquierda
  };

  private readonly List<Unidad> objetivos = new List<Unidad>(MaximoObjetivos);
  private readonly Image[] marcas = new Image[MaximoObjetivos];
  private Canvas canvas;
  private Unidad apuntado;
  private Vector2 cursorAlApuntar;
  private bool focoDeCruceta;
  private readonly Unidad[] asignados = new Unidad[MaximoObjetivos];
  private Habilidad habilidadAsignada;
  private Unidad actorAsignado;
  private FamiliaGlifosMando familiaMarcas;
  private bool marcasCargadas;
  private bool marcasDePaso;
  private bool stickCentrado;
  private readonly List<Casilla> destinos = new List<Casilla>(MaximoObjetivos);
  private List<Casilla> rangoRevisado;
  private float proximaRevisionPasos;

  public static ObjetivosMandoBatalla Crear(Transform padre)
  {
    GameObject canvasGo = new GameObject("ObjetivosMandoBatalla");
    canvasGo.transform.SetParent(padre, false);
    Canvas canvas = canvasGo.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
    canvas.sortingOrder = 32000;

    ObjetivosMandoBatalla objetivos = canvasGo.AddComponent<ObjetivosMandoBatalla>();
    objetivos.canvas = canvas;
    for (int i = 0; i < MaximoObjetivos; i++)
    {
      GameObject marcaGo = new GameObject("Marca" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
      marcaGo.transform.SetParent(canvasGo.transform, false);
      Image marca = marcaGo.GetComponent<Image>();
      marca.raycastTarget = false;
      marca.preserveAspect = true;
      marca.enabled = false;
      RectTransform rect = marca.rectTransform;
      rect.anchorMin = rect.anchorMax = Vector2.zero;
      rect.pivot = new Vector2(0.5f, 0f);
      objetivos.marcas[i] = marca;
    }

    canvas.enabled = false;
    return objetivos;
  }

  private void Update()
  {
    Vector2 eje = EntradaMando.EjeStickDerecho;
    bool paso = TomarInclinacion(eje, ref stickCentrado);
    BattleManager batalla = BattleManager.Instance;
    if (batalla && batalla.isActiveAndEnabled) { EntradaMando.ReservarGlifo(GlifoMando.StickDer); }
    if (!ObtenerObjetivos())
    {
      if (actorAsignado || habilidadAsignada)
      {
        System.Array.Clear(asignados, 0, asignados.Length);
        habilidadAsignada = null;
        actorAsignado = null;
        focoDeCruceta = false;
        apuntado = null;
      }
      if (!MostrarPasos(batalla, eje, paso)) { Ocultar(); }
      return;
    }

    // La cruceta elige objetivo: mientras tanto no cambia de habilidad.
    AtajosOpcionesMando.ReservarCruceta();
    rangoRevisado = null;
    CargarSprites(false);

    if (!canvas.enabled) { canvas.enabled = true; }

    float lado = Mathf.Round(LadoReferencia1080p * (Screen.height / 1080f));
    bool conRB = EntradaMando.HombroDerechoHeld();
    for (int i = 0; i < marcas.Length; i++)
    {
      Image marca = marcas[i];
      bool usada = asignados[i] != null;
      if (marca.enabled != usada) { marca.enabled = usada; }
      if (!usada) { continue; }

      Unidad unidad = asignados[i];
      Vector2 arriba = PuntoPantalla(unidad, 1f);
      RectTransform rect = marca.rectTransform;
      rect.sizeDelta = new Vector2(lado, lado);
      rect.anchoredPosition = new Vector2(Mathf.Round(arriba.x), Mathf.Round(arriba.y + lado * 0.15f));
      // El objetivo apuntado se resalta un poco.
      rect.localScale = unidad == apuntado ? Vector3.one * 1.2f : Vector3.one;

      bool pulsado = EntradaMando.CrucetaDown(i % 4) && conRB == (i >= 4);
      if (!pulsado) { continue; }

      if (EntradaMando.ClicProgramado || EntradaMando.EscapeDown() || EntradaPuntero.GetMouseButtonDown(0)
        || EntradaPuntero.GetMouseButtonDown(1) || EntradaMando.GlifoPresionado(GlifoMando.Norte)) return;
      if (apuntado == unidad)
      {
        apuntado = null;
        focoDeCruceta = false;
        batalla.ConfirmarObjetivoConMando(unidad);
      }
      else
      {
        apuntado = unidad;
        EntradaMando.MoverCursorA(PuntoPantalla(unidad, 0.2f));
        cursorAlApuntar = EntradaMando.PosicionCursor;
        focoDeCruceta = true;
        EntradaMando.Vibrar(0.05f, 0.12f, 0.03f);
      }
      return;
    }
  }

  // Se ejecuta antes de que A llegue al emulador de mouse. Mover el cursor a mano devuelve A al puntero.
  internal void ConfirmarConA()
  {
    if (!focoDeCruceta) return;
    if ((EntradaMando.PosicionCursor - cursorAlApuntar).sqrMagnitude > 4f || !EntradaMando.MostrarGlifos)
    {
      focoDeCruceta = false;
      return;
    }
    BattleManager batalla = BattleManager.Instance;
    if (!batalla || batalla.unidadActiva != actorAsignado || batalla.HabilidadActiva != habilidadAsignada
      || !batalla.PuedeApuntarConMando || EntradaMando.ClicProgramado
      || EntradaMando.EscapeDown() || EntradaMando.GlifoPresionado(GlifoMando.Norte)
      || !EntradaMando.ConsumirSeleccionDeMando()) return;
    // Si el blanco acaba de perder validez, consumir A evita que la unidad de atrás reciba el clic.
    var elegido = apuntado;
    apuntado = null;
    focoDeCruceta = false;
    if (elegido) batalla.ConfirmarObjetivoConMando(elegido);
  }

  // Consumir la inclinación aun si el destino está bloqueado o hay una ventana abierta.
  // Girar el stick sin soltarlo nunca encadena dos órdenes.
  private static bool TomarInclinacion(Vector2 eje, ref bool centrado)
  {
    if (eje.sqrMagnitude <= 0.30f * 0.30f) { centrado = true; }
    if (!centrado || eje.sqrMagnitude < 0.65f * 0.65f) { return false; }
    centrado = false;
    return true;
  }

  private static Vector2Int DireccionPaso(Vector2 eje)
  {
    const float tangenteMedioSector = 0.41421356f; // 22,5 grados
    int x = Mathf.Abs(eje.x) > Mathf.Abs(eje.y) * tangenteMedioSector ? (int)Mathf.Sign(eje.x) : 0;
    int y = Mathf.Abs(eje.y) > Mathf.Abs(eje.x) * tangenteMedioSector ? (int)Mathf.Sign(eje.y) : 0;
    return new Vector2Int(x, y);
  }

  private bool MostrarPasos(BattleManager batalla, Vector2 eje, bool paso)
  {
    if (!batalla || !batalla.isActiveAndEnabled || !EntradaMando.HayMando || !EntradaMando.MostrarGlifos
      || !batalla.PuedeDarPasoConMando || batalla.EntradaBatallaBloqueadaPorUI
      || batalla.PausaCombateActiva || batalla.EsperaPorLecturaLogActiva
      || EntradaTextoUI.BloquearAtajos || Hotkeys.Capturing || BitacoraPestanas.CerradaEnCombateEsteFrame
      || (TutorialTooltipManager.Instance && TutorialTooltipManager.Instance.EstaMostrandoTooltip)) { return false; }

    Unidad unidad = batalla.unidadActiva;
    Casilla origen = unidad.CasillaPosicion;
    if (!origen || unidad.movimientoEnCurso || unidad.CasillaDeseadaMov || unidad.CasillaForzadoaMover
      || unidad.estado_inmovil > 0 || (unidad is ClaseAlabardero alabardero && !alabardero.PuedeMoverseNormalmente()))
      return false;
    Camera camara = Camera.main;
    if (!camara || batalla.lCasillasMovimiento == null) { return false; }

    // Validar al inclinar y al cambiar el rango. En reposo, espaciar la consulta de huellas y costes.
    if (paso || rangoRevisado != batalla.lCasillasMovimiento || Time.unscaledTime >= proximaRevisionPasos)
    {
      destinos.Clear();
      rangoRevisado = batalla.lCasillasMovimiento;
      foreach (Casilla casilla in rangoRevisado)
      {
        if (casilla && casilla.AdmitePasoDeMando(unidad)) { destinos.Add(casilla); }
      }
      proximaRevisionPasos = Time.unscaledTime + 0.12f;
    }

    apuntado = null;
    CargarSprites(true);
    canvas.enabled = destinos.Count > 0;
    Vector3 centro = camara.WorldToScreenPoint(origen.transform.position);
    Vector2Int direccion = DireccionPaso(eje);
    float lado = Mathf.Max(17f, Mathf.Round(25f * Screen.height / 1080f));
    Casilla elegida = null;
    for (int i = 0; i < marcas.Length; i++)
    {
      Image marca = marcas[i];
      marca.enabled = i < destinos.Count;
      if (!marca.enabled) { continue; }
      Casilla destino = destinos[i];
      Vector3 punto = camara.WorldToScreenPoint(destino.transform.position);
      if (punto.z <= 0f) { marca.enabled = false; continue; }
      RectTransform rect = marca.rectTransform;
      rect.sizeDelta = new Vector2(lado, lado);
      rect.localScale = Vector3.one;
      rect.anchoredPosition = new Vector2(Mathf.Round(punto.x), Mathf.Round(punto.y - lado * 0.8f));
      int dx = destino.posX == origen.posX ? 0 : (int)Mathf.Sign(punto.x - centro.x);
      int dy = destino.posY == origen.posY ? 0 : (int)Mathf.Sign(punto.y - centro.y);
      if (paso && dx == direccion.x && dy == direccion.y) { elegida = destino; }
    }

    if (elegida && !EntradaMando.ClicProgramado && !EntradaMando.BotonPulsadoConPaso()
      && !Input.anyKeyDown && !EntradaPuntero.GetMouseButtonDown(0))
    {
      elegida.MoverConMando(unidad);
      Ocultar();
    }
    return true;
  }

  private bool ObtenerObjetivos()
  {
    objetivos.Clear();
    if (!EntradaMando.HayMando || !EntradaMando.MostrarGlifos) { return false; }

    BattleManager batalla = BattleManager.Instance;
    if (batalla && !batalla.EntradaBatallaBloqueadaPorUI && batalla.SeleccionandoObjetivo
        && (batalla.EsperaPorLecturaLogActiva || (batalla.scUIInfoChar && batalla.scUIInfoChar.unidadFijadaActual)))
      AtajosOpcionesMando.ReservarCruceta();
    if (!batalla || !batalla.PuedeApuntarConMando) { return false; }
    if (habilidadAsignada != batalla.HabilidadActiva || actorAsignado != batalla.unidadActiva)
    {
      System.Array.Clear(asignados, 0, asignados.Length);
      apuntado = null;
      focoDeCruceta = false;
      habilidadAsignada = batalla.HabilidadActiva;
      actorAsignado = batalla.unidadActiva;
    }

    List<Unidad> posibles = batalla.lUnidadesPosiblesHabilidadActiva;
    if (posibles == null) { return false; }

    foreach (Unidad unidad in posibles)
      if (batalla.EsObjetivoDeCruceta(unidad) && !objetivos.Contains(unidad))
        objetivos.Add(unidad);

    if (!objetivos.Contains(apuntado)) apuntado = null;
    if (objetivos.Count == 0)
    {
      System.Array.Clear(asignados, 0, asignados.Length);
      // Conservar A hasta que se consuma aunque haya desaparecido el último blanco.
      return focoDeCruceta;
    }
    ActualizarAsignaciones();
    return true;
  }

  private void ActualizarAsignaciones()
  {
    // Sólo se liberan los botones de quienes dejaron de ser objetivos de esta habilidad.
    for (int i = 0; i < asignados.Length; i++)
    {
      if (asignados[i] && !objetivos.Contains(asignados[i])) asignados[i] = null;
      else if (asignados[i]) objetivos.Remove(asignados[i]);
      else asignados[i] = null;
    }
    if (objetivos.Count == 0) return;

    objetivos.Sort((a, b) =>
    {
      int fila = b.CasillaPosicion.posY.CompareTo(a.CasillaPosicion.posY);
      if (fila != 0) return fila;
      return PuntoPantalla(a, 0.5f).x.CompareTo(PuntoPantalla(b, 0.5f).x);
    });
    int nuevo = 0;
    for (int i = 0; i < asignados.Length && nuevo < objetivos.Count; i++)
      if (!asignados[i]) asignados[i] = objetivos[nuevo++];
  }

  // Punto de la imagen de la unidad en pixeles de pantalla: altura 0 = pies, 1 = cabeza.
  private static Vector2 PuntoPantalla(Unidad unidad, float altura)
  {
    if (BattleManager.Instance.VistaTacticaActiva)
    {
      return Camera.main.WorldToScreenPoint(unidad.CasillaPosicion.PuntoRetratoTactico(altura));
    }
    RectTransform rect = unidad.uImage.rectTransform;
    Canvas canvas = unidad.uImage.canvas;
    Camera camara = null;
    if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
    {
      camara = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
    }

    Rect r = rect.rect;
    Vector3 punto = rect.TransformPoint(new Vector3(r.center.x, r.yMin + r.height * altura));
    return RectTransformUtility.WorldToScreenPoint(camara, punto);
  }

  private void CargarSprites(bool movimiento)
  {
    FamiliaGlifosMando familia = GlifosMando.Familia;
    if (marcasCargadas && familia == familiaMarcas && marcasDePaso == movimiento) { return; }

    for (int i = 0; i < marcas.Length; i++)
    {
      marcas[i].sprite = GlifosMando.Obtener(movimiento ? GlifoMando.StickDer : Glifos[i], familia);
      marcas[i].color = movimiento ? new Color(1f, 1f, 1f, 0.62f) : Color.white;
    }

    marcasDePaso = movimiento;
    familiaMarcas = familia;
    marcasCargadas = true;
  }

  private void Ocultar()
  {
    rangoRevisado = null;
    apuntado = null;
    if (canvas != null && canvas.enabled) { canvas.enabled = false; }
  }
}
