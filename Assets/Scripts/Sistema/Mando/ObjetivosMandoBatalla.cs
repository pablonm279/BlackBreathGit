using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Elegir objetivo en combate sin mover el cursor: mientras se apunta una habilidad, cada objetivo posible muestra
// encima un boton del mando (cruceta ↑ → ↓ ←, y RB + cruceta para el 5.º al 8.º). La primera pulsacion lleva el
// cursor a ese objetivo (se ve la probabilidad de golpe, como al pasar el mouse); la segunda, o A, lo confirma.
// El clic es el mismo que haria el jugador con el cursor, asi que no cambia ninguna regla del combate.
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
  private FamiliaGlifosMando familiaMarcas;
  private bool marcasCargadas;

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
    if (!ObtenerObjetivos())
    {
      Ocultar();
      return;
    }

    // La cruceta elige objetivo: mientras tanto no cambia de habilidad.
    AtajosOpcionesMando.ReservarCruceta();
    CargarSprites();

    if (!canvas.enabled) { canvas.enabled = true; }

    float lado = Mathf.Round(LadoReferencia1080p * (Screen.height / 1080f));
    bool conRB = EntradaMando.HombroDerechoHeld();
    for (int i = 0; i < marcas.Length; i++)
    {
      Image marca = marcas[i];
      bool usada = i < objetivos.Count;
      if (marca.enabled != usada) { marca.enabled = usada; }
      if (!usada) { continue; }

      Unidad unidad = objetivos[i];
      Vector2 arriba = PuntoPantalla(unidad, 1f);
      RectTransform rect = marca.rectTransform;
      rect.sizeDelta = new Vector2(lado, lado);
      rect.anchoredPosition = new Vector2(Mathf.Round(arriba.x), Mathf.Round(arriba.y + lado * 0.15f));
      // El objetivo apuntado se resalta un poco.
      rect.localScale = unidad == apuntado ? Vector3.one * 1.2f : Vector3.one;

      bool pulsado = EntradaMando.CrucetaDown(i % 4) && conRB == (i >= 4);
      if (!pulsado) { continue; }

      Vector2 punto = PuntoPantalla(unidad, 0.2f);
      if (EntradaMando.ClicProgramado) { break; }
      if (apuntado == unidad)
      {
        var batalla = BattleManager.Instance;
        var habilidad = batalla.HabilidadActiva;
        EntradaMando.ProgramarClic(punto, () => batalla && batalla.HabilidadActiva == habilidad
          && PuedeApuntar(batalla) && unidad && unidad.uImage && unidad.uImage.isActiveAndEnabled
          && !unidad.EstaOcultoVisualmenteParaJugador() && batalla.lUnidadesPosiblesHabilidadActiva.Contains(unidad)
          && !EntradaMando.EscapeDown() && !batalla.EstaPunteroSobreUIExterna()
          && (PuntoPantalla(unidad, .2f) - EntradaMando.PosicionCursor).sqrMagnitude < 16f);
      }
      else
      {
        apuntado = unidad;
        EntradaMando.MoverCursorA(punto);
        EntradaMando.Vibrar(0.05f, 0.12f, 0.03f);
      }
    }
  }

  private bool ObtenerObjetivos()
  {
    objetivos.Clear();
    if (!EntradaMando.HayMando || !EntradaMando.MostrarGlifos) { return false; }

    BattleManager batalla = BattleManager.Instance;
    if (batalla && !batalla.EntradaBatallaBloqueadaPorUI && batalla.SeleccionandoObjetivo
        && (batalla.EsperaPorLecturaLogActiva || (batalla.scUIInfoChar && batalla.scUIInfoChar.unidadFijadaActual)))
      AtajosOpcionesMando.ReservarCruceta();
    if (!PuedeApuntar(batalla)) { return false; }

    List<Unidad> posibles = batalla.lUnidadesPosiblesHabilidadActiva;
    if (posibles == null) { return false; }

    for (int i = 0; i < posibles.Count && objetivos.Count < MaximoObjetivos; i++)
    {
      Unidad unidad = posibles[i];
      if (unidad == null || unidad.uImage == null || !unidad.gameObject.activeInHierarchy
        || !unidad.uImage.gameObject.activeInHierarchy || !unidad.uImage.enabled || unidad.EstaOcultoVisualmenteParaJugador())
      {
        continue;
      }

      objetivos.Add(unidad);
    }

    if (objetivos.Count == 0) { return false; }

    // Orden de lectura en pantalla: filas de arriba hacia abajo, y en cada fila de izquierda a derecha.
    objetivos.Sort((a, b) =>
    {
      Vector2 pa = PuntoPantalla(a, 0.5f);
      Vector2 pb = PuntoPantalla(b, 0.5f);
      if (Mathf.Abs(pa.y - pb.y) > Screen.height * 0.04f) { return pb.y.CompareTo(pa.y); }
      return pa.x.CompareTo(pb.x);
    });

    if (apuntado != null && !objetivos.Contains(apuntado)) { apuntado = null; }
    return true;
  }

  private static bool PuedeApuntar(BattleManager batalla)
  {
    return batalla && batalla.isActiveAndEnabled && batalla.SeleccionandoObjetivo && batalla.HabilidadActiva
      && batalla.unidadActiva && !batalla.unidadActiva.GetComponent<IAUnidad>()
      && !batalla.EntradaBatallaBloqueadaPorUI && !batalla.EsperaPorLecturaLogActiva && !batalla.PausaCombateActiva
      && (!batalla.scUIInfoChar || !batalla.scUIInfoChar.unidadFijadaActual)
      && !EntradaTextoUI.BloquearAtajos && !Hotkeys.Capturing;
  }

  // Punto de la imagen de la unidad en pixeles de pantalla: altura 0 = pies, 1 = cabeza.
  private static Vector2 PuntoPantalla(Unidad unidad, float altura)
  {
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

  private void CargarSprites()
  {
    FamiliaGlifosMando familia = GlifosMando.Familia;
    if (marcasCargadas && familia == familiaMarcas) { return; }

    for (int i = 0; i < marcas.Length; i++)
    {
      marcas[i].sprite = GlifosMando.Obtener(Glifos[i], familia);
    }

    familiaMarcas = familia;
    marcasCargadas = true;
  }

  private void Ocultar()
  {
    apuntado = null;
    if (canvas != null && canvas.enabled) { canvas.enabled = false; }
  }
}
