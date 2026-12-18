using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Muestra la descripcion de una habilidad mencionada dentro de otra (link "skill-ref:<Clase>") como un cuadro
// extra a la derecha del cuadro de descripcion actual: clon del mismo fondo, al 90% de escala y con un margen.
public static class HabilidadRefPopup
{
  private const float Escala = 0.9f;
  private const float MargenCanvas = 14f;
  private const float AlturaMinima = 60f;

  private static GameObject clon;
  private static GameObject raizTemporales;
  private static readonly Dictionary<string, Habilidad> temporales = new Dictionary<string, Habilidad>();

  // Habilidad de la misma unidad que la que se esta mostrando; si no existe, una instancia temporal.
  public static Habilidad Resolver(string nombreTipo, Habilidad contexto)
  {
    if (contexto != null && contexto.scEstaUnidad != null)
    {
      foreach (Habilidad candidata in contexto.scEstaUnidad.GetComponents<Habilidad>())
      {
        if (candidata != null && EsDeTipo(candidata.GetType(), nombreTipo))
        {
          return candidata;
        }
      }
    }

    if (temporales.TryGetValue(nombreTipo, out Habilidad existente) && existente != null)
    {
      return existente;
    }

    Type tipo = Type.GetType(nombreTipo);
    if (tipo == null || !typeof(Habilidad).IsAssignableFrom(tipo))
    {
      return null;
    }

    if (raizTemporales == null)
    {
      raizTemporales = new GameObject("HabilidadesRef(Auto)") { hideFlags = HideFlags.HideAndDontSave };
      raizTemporales.SetActive(false); // evita que Awake corra solo; se llama a mano
    }

    Habilidad creada = (Habilidad)raizTemporales.AddComponent(tipo);
    creada.Awake();
    temporales[nombreTipo] = creada;
    return creada;
  }

  private static bool EsDeTipo(Type tipo, string nombre)
  {
    for (Type t = tipo; t != null && t != typeof(Habilidad); t = t.BaseType)
    {
      if (t.Name == nombre)
      {
        return true;
      }
    }

    return false;
  }

  public static void Mostrar(Habilidad habilidad, TextMeshProUGUI textoOrigen)
  {
    Ocultar();
    if (habilidad == null || textoOrigen == null)
    {
      return;
    }

    if (textoOrigen.GetComponentInParent<TooltipFolioCombate>() is TooltipFolioCombate folio)
    {
      MostrarFolio(habilidad, textoOrigen.spriteAsset, (RectTransform)folio.transform);
      return;
    }

    TooltipAutoHeight autoAltura = textoOrigen.GetComponentInParent<TooltipAutoHeight>();
    RectTransform panelOrigen = autoAltura != null && autoAltura.Fondo != null
      ? autoAltura.Fondo
      : textoOrigen.transform.parent as RectTransform;
    if (panelOrigen == null || panelOrigen.parent == null)
    {
      return;
    }

    habilidad.ActualizarDescripcion();
    string descripcion = BotonHabilidad.ConstruirDescripcionFormateada(habilidad, textoOrigen.spriteAsset, false, false);

    string rutaTexto = RutaRelativa(panelOrigen, textoOrigen.transform);

    clon = UnityEngine.Object.Instantiate(panelOrigen.gameObject, panelOrigen.parent);
    clon.name = "HabilidadRefPopup(Clon)";
    foreach (TerminoHoverDetector detector in clon.GetComponentsInChildren<TerminoHoverDetector>(true))
    {
      UnityEngine.Object.Destroy(detector);
    }

    foreach (Graphic grafico in clon.GetComponentsInChildren<Graphic>(true))
    {
      grafico.raycastTarget = false;
    }

    Transform transformTexto = string.IsNullOrEmpty(rutaTexto) ? clon.transform : clon.transform.Find(rutaTexto);
    TextMeshProUGUI textoClon = transformTexto != null ? transformTexto.GetComponent<TextMeshProUGUI>() : null;
    if (textoClon == null)
    {
      Ocultar();
      return;
    }

    RectTransform rectClon = (RectTransform)clon.transform;
    // Medir la habilidad enlazada sin heredar la reducción del texto del cuadro principal.
    Vector2 margenes = autoAltura != null ? Vector2.zero : Vector2.one * (2 * BotonHabilidad.MargenDescripcionBatalla);
    textoClon.rectTransform.localScale = Vector3.one;
    textoClon.rectTransform.sizeDelta = -margenes;
    float anchoBase = autoAltura != null ? autoAltura.AnchoBase : textoOrigen.rectTransform.rect.width + margenes.x;
    rectClon.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, anchoBase);
    clon.SetActive(true);

    EscaladoFuentesGlobal.RegistrarClon(textoOrigen, textoClon);
    TooltipFolioHabilidad.Aplicar(textoClon, rectClon, descripcion);
    textoClon.ForceMeshUpdate();
    float anchoTexto = Mathf.Max(1f, textoClon.rectTransform.rect.width);
    float altoTexto = textoClon.GetPreferredValues(descripcion, anchoTexto, 0f).y;
    float margenVertical = Mathf.Max(0f, rectClon.rect.height - textoClon.rectTransform.rect.height);
    var canvas = panelOrigen.GetComponentInParent<Canvas>();
    float altoMaximo = canvas && canvas.rootCanvas.transform is RectTransform raiz
      ? Mathf.Max(AlturaMinima, (raiz.rect.height-24f) / Mathf.Max(.01f, panelOrigen.localScale.y*Escala)) : Mathf.Infinity;
    Vector2 reducido = TooltipFolioHabilidad.EncajarTexto(textoClon.rectTransform,
      new Vector2(anchoBase, Mathf.Max(AlturaMinima, altoTexto + margenVertical)), new Vector2(anchoBase, altoMaximo), margenes);
    rectClon.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, reducido.x);
    rectClon.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, reducido.y);

    rectClon.localScale = panelOrigen.localScale * Escala;
    Colocar(rectClon, panelOrigen);
    clon.transform.SetAsLastSibling();
  }

  private static void MostrarFolio(Habilidad habilidad, TMP_SpriteAsset atlas, RectTransform panelOrigen)
  {
    if (panelOrigen.parent == null) return;
    habilidad.ActualizarDescripcion();

    // No clonar la celda que disparó el glosario: un enlace referencia
    // otra habilidad completa. Como el popup anterior, no acepta raycasts.
    clon = new GameObject("HabilidadRefPopup(Folio)", typeof(RectTransform), typeof(Image));
    clon.layer = panelOrigen.gameObject.layer;
    clon.GetComponent<Image>().raycastTarget = false;
    RectTransform rect = (RectTransform)clon.transform;
    rect.SetParent(panelOrigen.parent, false);
    rect.localScale = panelOrigen.localScale * Escala;
    var texto = LibroUI.Caja(rect, "Datos originales", 0, 0, 1, 1).gameObject.AddComponent<TextMeshProUGUI>();
    texto.raycastTarget = false;
    var folio = clon.AddComponent<TooltipFolioCombate>();
    folio.Preparar(texto, habilidad, atlas,
      BotonHabilidad.ConstruirDescripcionFormateada(habilidad, atlas, false, false), false);

    float ancho = panelOrigen.rect.width;
    var canvas = panelOrigen.GetComponentInParent<Canvas>();
    float alto = canvas && canvas.rootCanvas.transform is RectTransform raiz
      ? Mathf.Max(AlturaMinima, (raiz.rect.height - 24f) / Mathf.Max(.01f, rect.localScale.y))
      : Mathf.Infinity;
    rect.sizeDelta = folio.Medir(ancho, alto, true);
    Colocar(rect, panelOrigen);
    rect.SetAsLastSibling();
  }

  public static void Ocultar()
  {
    if (clon != null)
    {
      UnityEngine.Object.Destroy(clon);
      clon = null;
    }
  }

  private static string RutaRelativa(Transform raiz, Transform destino)
  {
    if (destino == raiz)
    {
      return string.Empty;
    }

    string ruta = destino.name;
    for (Transform t = destino.parent; t != null && t != raiz; t = t.parent)
    {
      ruta = t.name + "/" + ruta;
    }

    return ruta;
  }

  // A la derecha del cuadro original, alineado arriba y con margen; si no entra, a la izquierda.
  private static void Colocar(RectTransform rectClon, RectTransform original)
  {
    Vector3[] esquinasOrigen = new Vector3[4];
    original.GetWorldCorners(esquinasOrigen);
    float mundoPorUnidad = original.rect.width > 0f ? (esquinasOrigen[3].x - esquinasOrigen[0].x) / original.rect.width : 1f;
    float margen = MargenCanvas * mundoPorUnidad;

    rectClon.pivot = new Vector2(0f, 1f);
    rectClon.position = new Vector3(esquinasOrigen[3].x + margen, esquinasOrigen[1].y, original.position.z);

    Vector3[] esquinas = new Vector3[4];
    rectClon.GetWorldCorners(esquinas);
    float ancho = esquinas[3].x - esquinas[0].x;
    Canvas canvas = original.GetComponentInParent<Canvas>();
    Camera camara = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

    float altoPx = RectTransformUtility.WorldToScreenPoint(camara, esquinas[1]).y
      - RectTransformUtility.WorldToScreenPoint(camara, esquinas[0]).y;
    if (altoPx > Screen.height - 20f && Screen.height > 20)
    {
      rectClon.localScale *= (Screen.height - 20f) / altoPx;
      rectClon.GetWorldCorners(esquinas);
      ancho = esquinas[3].x - esquinas[0].x;
    }

    float derechaPantalla = RectTransformUtility.WorldToScreenPoint(camara, esquinas[3]).x;
    if (derechaPantalla > Screen.width)
    {
      rectClon.position = new Vector3(esquinasOrigen[0].x - margen - ancho, rectClon.position.y, rectClon.position.z);
      rectClon.GetWorldCorners(esquinas);

      // Si tampoco entra a la izquierda, se pega al borde de la pantalla (aunque tape algo del cuadro original).
      float izquierdaPantalla = RectTransformUtility.WorldToScreenPoint(camara, esquinas[0]).x;
      if (izquierdaPantalla < 0f)
      {
        float mundoPorPixel = ancho / Mathf.Max(1f, RectTransformUtility.WorldToScreenPoint(camara, esquinas[3]).x - izquierdaPantalla);
        rectClon.position += new Vector3(-izquierdaPantalla * mundoPorPixel, 0f, 0f);
        rectClon.GetWorldCorners(esquinas);
      }
    }

    float pxAMundo = Screen.height > 0 ? (esquinas[1].y - esquinas[0].y) / Mathf.Max(1f, RectTransformUtility.WorldToScreenPoint(camara, esquinas[1]).y - RectTransformUtility.WorldToScreenPoint(camara, esquinas[0]).y) : 1f;
    float superior = RectTransformUtility.WorldToScreenPoint(camara, esquinas[1]).y;
    float inferior = RectTransformUtility.WorldToScreenPoint(camara, esquinas[0]).y;
    float desplazamientoPx = 0f;
    if (superior > Screen.height) { desplazamientoPx = Screen.height - superior; }
    if (inferior + desplazamientoPx < 0f) { desplazamientoPx = -inferior; }
    if (desplazamientoPx != 0f)
    {
      rectClon.position += new Vector3(0f, desplazamientoPx * pxAMundo, 0f);
    }
  }
}
