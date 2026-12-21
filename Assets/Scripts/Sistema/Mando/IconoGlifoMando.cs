using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Muestra el glifo de un boton del mando en lugar de un texto de atajo de teclado (por ejemplo "1" en el boton
// de una habilidad o "(Hotkey: C)" en la campania) mientras el jugador usa el mando. Al volver al teclado o al
// mouse, el texto original reaparece tal cual: el componente nunca cambia el texto, solo lo oculta.
[DisallowMultipleComponent]
public sealed class IconoGlifoMando : MonoBehaviour
{
  private const float FactorTamano = 1.5f;
  private const float TamanoMinimo = 14f;
  private const float TamanoMaximo = 64f;

  private TMP_Text texto;
  private Image imagen;
  private GlifoMando glifo = GlifoMando.Ninguno;
  private GlifoMando glifoAplicado = GlifoMando.Ninguno;
  private FamiliaGlifosMando familiaAplicada;
  private bool textoOcultoPorEsteComponente, ocultarSinAtajo;
  private float tamanoAplicado = -1f;
  private HorizontalAlignmentOptions alineacionAplicada;

  public GlifoMando Glifo
  {
    get { return glifo; }
    set { glifo = value; }
  }

  // Agrega (o reutiliza) el componente en el objeto del texto y le asigna el glifo.
  public static IconoGlifoMando Asignar(TMP_Text texto, GlifoMando glifo, bool ocultarSinAtajo = false)
  {
    if (texto == null) { return null; }

    IconoGlifoMando icono = texto.GetComponent<IconoGlifoMando>();
    if (icono == null)
    {
      if (glifo == GlifoMando.Ninguno && !ocultarSinAtajo) { return null; }
      icono = texto.gameObject.AddComponent<IconoGlifoMando>();
    }

    icono.texto = texto;
    icono.glifo = glifo;
    icono.ocultarSinAtajo = ocultarSinAtajo;
    icono.Refrescar();
    return icono;
  }

  private void Awake()
  {
    if (texto == null)
    {
      texto = GetComponent<TMP_Text>();
    }
  }

  private void LateUpdate()
  {
    Refrescar();
  }

  private void Refrescar()
  {
    if (texto == null) { return; }

    Sprite sprite = null;
    bool mostrar = glifo != GlifoMando.Ninguno && EntradaMando.MostrarGlifos;
    if (mostrar)
    {
      FamiliaGlifosMando familia = GlifosMando.Familia;
      if (imagen == null || glifoAplicado != glifo || familiaAplicada != familia)
      {
        sprite = GlifosMando.Obtener(glifo, familia);
        if (sprite == null)
        {
          mostrar = false;
        }
        else
        {
          AsegurarImagen();
          imagen.sprite = sprite;
          glifoAplicado = glifo;
          familiaAplicada = familia;
        }
      }
    }

    if (mostrar)
    {
      AjustarImagen();
      if (!imagen.enabled) { imagen.enabled = true; }
      if (texto.enabled)
      {
        texto.enabled = false;
        textoOcultoPorEsteComponente = true;
      }
      return;
    }

    if (imagen != null && imagen.enabled) { imagen.enabled = false; }
    if (ocultarSinAtajo && glifo == GlifoMando.Ninguno && EntradaMando.MostrarGlifos)
    {
      if (texto.enabled) { texto.enabled = false; textoOcultoPorEsteComponente = true; }
      return;
    }
    RestaurarTexto();
  }

  private void AsegurarImagen()
  {
    if (imagen != null) { return; }

    GameObject objeto = new GameObject("GlifoMando", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    objeto.layer = gameObject.layer;
    RectTransform rect = (RectTransform)objeto.transform;
    rect.SetParent(transform, false);
    imagen = objeto.GetComponent<Image>();
    imagen.raycastTarget = false;
    imagen.preserveAspect = true;
    imagen.enabled = false;
  }

  private void AjustarImagen()
  {
    RectTransform rectTexto = texto.rectTransform;
    float lado = Mathf.Clamp(texto.fontSize * FactorTamano, TamanoMinimo, TamanoMaximo);
    float alto = rectTexto.rect.height;
    if (alto > 1f)
    {
      lado = Mathf.Min(lado, Mathf.Max(TamanoMinimo, alto * 1.6f));
    }

    HorizontalAlignmentOptions alineacion = texto.horizontalAlignment;
    if (Mathf.Approximately(lado, tamanoAplicado) && alineacion == alineacionAplicada) { return; }
    tamanoAplicado = lado;
    alineacionAplicada = alineacion;

    float x = 0.5f;
    if (alineacion == HorizontalAlignmentOptions.Left) { x = 0f; }
    else if (alineacion == HorizontalAlignmentOptions.Right) { x = 1f; }

    RectTransform rect = imagen.rectTransform;
    rect.anchorMin = rect.anchorMax = new Vector2(x, 0.5f);
    rect.pivot = new Vector2(x, 0.5f);
    rect.anchoredPosition = Vector2.zero;
    rect.sizeDelta = new Vector2(lado, lado);
  }

  private void RestaurarTexto()
  {
    if (textoOcultoPorEsteComponente && texto != null)
    {
      texto.enabled = true;
    }

    textoOcultoPorEsteComponente = false;
  }

  private void OnDestroy()
  {
    RestaurarTexto();
  }
}
