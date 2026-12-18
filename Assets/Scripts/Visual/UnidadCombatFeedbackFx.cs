using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UnidadCombatFeedbackFx : MonoBehaviour
{
  private const string OverlayRootName = "CombatFeedbackFx";
  private const float EscalaImpacto = 0.9f;
  private const int PrimerTipoDanioElemental = 4;
  private const int UltimoTipoDanioElemental = 11;
  private const int SalvacionFortaleza = 1;
  private const int SalvacionReflejos = 2;
  private const int SalvacionMental = 3;

  [Header("Impacto")]
  [SerializeField] private float duracionImpacto = 0.18f;
  [SerializeField] private float duracionImpactoCritico = 0.24f;
  [SerializeField] private float duracionImpactoBonusElemental = 0.18f;
  [SerializeField] private float duracionMissGlint = 0.14f;
  [SerializeField] private float duracionSalvacionMental = 0.58f;
  [SerializeField] private float duracionSalvacionReflejos = 0.26f;
  [SerializeField] private float duracionSalvacionFortaleza = 0.48f;
  [SerializeField] private float duracionSalvacionFallida = 0.16f;

  [Header("Resistencia Magica")]
  [SerializeField] private float duracionResistenciaMagica = 0.9f;
  [SerializeField, Range(0f, 1f)] private float intensidadResistenciaMagica = 0.5f;

  private Unidad unidad;
  private RectTransform imagenUnidad;
  private RectTransform overlayRoot;
  private CanvasGroup overlayGroup;
  private Image impactoAnillo;
  private Image impactoDestello;
  private readonly Image[] impactosBonusElementales = new Image[UltimoTipoDanioElemental + 1];
  private Image missGlint;
  private Image salvacionGlow;
  private Image salvacionAro;
  private Image salvacionMarcaA;
  private Image salvacionMarcaB;
  private Image salvacionMarcaC;

  // Resistencia Magica: leve dispersion de chispas que se desvanecen sobre la cabeza.
  private const int CantidadChispasResistenciaMagica = 9;
  private readonly Image[] chispasResistenciaMagica = new Image[CantidadChispasResistenciaMagica];
  private readonly Vector4[] paramsChispaRM = new Vector4[CantidadChispasResistenciaMagica]; // x: offsetX, y: demora(0..1), z: deriva X, w: ascenso
  private readonly float[] tamanoChispaRM = new float[CantidadChispasResistenciaMagica];
  private float tiempoResistenciaMagicaRestante = -1f;

  private float tiempoImpactoRestante = -1f;
  private readonly float[] tiempoImpactoBonusElemental = new float[UltimoTipoDanioElemental + 1];
  private float tiempoMissGlintRestante = -1f;
  private float tiempoSalvacionRestante = -1f;
  private float duracionImpactoActual;
  private float duracionSalvacionActual;
  private Color colorImpacto = Color.white;
  private bool impactoCritico;
  private bool impactoGuardia;
  private bool impactoSalvacionFallida;
  private int tipoImpacto;
  private int tipoSalvacion;
  private float faseSalvacion;

  private static Texture2D texturaSuave;
  private static Sprite spriteSuave;
  private static Texture2D texturaAnillo;
  private static Sprite spriteAnillo;
  private static Texture2D texturaEscudo;
  private static Sprite spriteEscudo;
  private static Texture2D texturaGlint;
  private static Sprite spriteGlint;

  private void Awake()
  {
    unidad = GetComponent<Unidad>();
  }

  private void LateUpdate()
  {
    if (!VincularImagenUnidad())
    {
      OcultarOverlay();
      return;
    }

    AsegurarOverlay();

    bool mostrar = unidad != null && unidad.gameObject.activeInHierarchy && unidad.HP_actual > 0f;
    if (!mostrar)
    {
      OcultarOverlay();
      return;
    }

    if (!overlayRoot.gameObject.activeSelf)
    {
      overlayRoot.gameObject.SetActive(true);
    }

    ActualizarOverlayBase();
    ActualizarImpacto();
    ActualizarImpactosBonusElementales();
    ActualizarMissGlint();
    ActualizarSalvacion();
    ActualizarResistenciaMagica();
  }

  private void OnDisable()
  {
    tiempoResistenciaMagicaRestante = -1f;
    tiempoImpactoRestante = -1f;
    for (int tipoDanio = PrimerTipoDanioElemental; tipoDanio <= UltimoTipoDanioElemental; tipoDanio++)
    {
      tiempoImpactoBonusElemental[tipoDanio] = -1f;
    }
    tiempoMissGlintRestante = -1f;
    tiempoSalvacionRestante = -1f;
    OcultarOverlay();
  }

  private void OnDestroy()
  {
    if (overlayRoot != null)
    {
      Destroy(overlayRoot.gameObject);
    }
  }

  public void PlayDamageImpact(Color color, bool critico, int tipoDanio, bool omitirFlashPantalla = false)
  {
    colorImpacto = AjustarColorImpacto(color, tipoDanio, false);
    impactoCritico = critico;
    impactoGuardia = false;
    impactoSalvacionFallida = false;
    tipoImpacto = tipoDanio;
    duracionImpactoActual = critico ? duracionImpactoCritico : duracionImpacto;
    tiempoImpactoRestante = duracionImpactoActual;

    if (!omitirFlashPantalla && critico)
    {
      ScreenFlash.FlashImpact(colorImpacto, 0.07f, 0.01f, 0.09f, 0f);
    }
    else if (!omitirFlashPantalla && tipoDanio >= 4)
    {
      ScreenFlash.FlashImpact(colorImpacto, 0.02f, 0.008f, 0.06f, 0f);
    }
  }

  public void PlayGuardImpact(Color color, bool omitirFlashPantalla = false)
  {
    TintaImpacto.Bloqueo(unidad, false);
    colorImpacto = AjustarColorImpacto(color, 0, true);
    impactoCritico = false;
    impactoGuardia = true;
    impactoSalvacionFallida = false;
    tipoImpacto = 0;
    duracionImpactoActual = duracionImpacto * 0.85f;
    tiempoImpactoRestante = duracionImpactoActual;
  }

  public void PlayElementalBonusImpact(int tipoDanio)
  {
    if (tipoDanio < PrimerTipoDanioElemental || tipoDanio > UltimoTipoDanioElemental || tipoDanio == 10)
    {
      return;
    }

    tiempoImpactoBonusElemental[tipoDanio] = Mathf.Max(0.01f, duracionImpactoBonusElemental);
  }

  public void PlaySaveSuccess(int tipo)
  {
    tipoSalvacion = Mathf.Clamp(tipo, SalvacionFortaleza, SalvacionMental);
    faseSalvacion = Random.Range(0f, Mathf.PI * 2f);

    switch (tipoSalvacion)
    {
      case SalvacionReflejos:
        duracionSalvacionActual = Mathf.Max(0.01f, duracionSalvacionReflejos);
        break;
      case SalvacionMental:
        duracionSalvacionActual = Mathf.Max(0.01f, duracionSalvacionMental);
        break;
      case SalvacionFortaleza:
      default:
        duracionSalvacionActual = Mathf.Max(0.01f, duracionSalvacionFortaleza);
        break;
    }

    tiempoSalvacionRestante = duracionSalvacionActual;
  }

  public void PlaySaveFailureImpact()
  {
    colorImpacto = new Color(0.74f, 0.7f, 0.82f, 1f);
    impactoCritico = false;
    impactoGuardia = false;
    impactoSalvacionFallida = true;
    tipoImpacto = 0;
    duracionImpactoActual = Mathf.Max(0.01f, duracionSalvacionFallida);
    tiempoImpactoRestante = duracionImpactoActual;
  }

  public void PlayMissGlint()
  {
    tiempoMissGlintRestante = Mathf.Max(0.01f, duracionMissGlint);
  }

  // La unidad resistio una habilidad de origen magico: chispas leves que se desvanecen sobre su cabeza.
  public void PlayMagicResist()
  {
    TintaImpacto.Bloqueo(unidad, true);
    for (int i = 0; i < CantidadChispasResistenciaMagica; i++)
    {
      paramsChispaRM[i] = new Vector4(
        Random.Range(-0.2f, 0.2f),   // dispersion horizontal inicial (fraccion del ancho)
        Random.Range(0f, 0.35f),     // demora de aparicion (fraccion de la duracion)
        Random.Range(-0.12f, 0.12f), // deriva horizontal durante el ascenso
        Random.Range(0.025f, 0.09f));  // ascenso (fraccion del alto)
      tamanoChispaRM[i] = Random.Range(0.035f, 0.075f);
    }

    tiempoResistenciaMagicaRestante = Mathf.Max(0.01f, duracionResistenciaMagica);
  }

  private bool VincularImagenUnidad()
  {
    if (unidad == null)
    {
      unidad = GetComponent<Unidad>();
      if (unidad == null || unidad.uImage == null)
      {
        return false;
      }
    }

    if (unidad.uImage == null)
    {
      return false;
    }

    RectTransform rect = unidad.uImage.rectTransform;
    if (rect == null || rect.parent == null)
    {
      return false;
    }

    if (imagenUnidad != rect)
    {
      imagenUnidad = rect;
      if (overlayRoot != null && overlayRoot.parent != imagenUnidad.parent)
      {
        Destroy(overlayRoot.gameObject);
        overlayRoot = null;
        overlayGroup = null;
        impactoAnillo = null;
        impactoDestello = null;
        missGlint = null;
      }
    }

    return imagenUnidad != null;
  }

  private void AsegurarOverlay()
  {
    if (imagenUnidad == null || overlayRoot != null)
    {
      return;
    }

    AsegurarSprites();

    GameObject rootGo = new GameObject(OverlayRootName, typeof(RectTransform), typeof(CanvasGroup));
    overlayRoot = rootGo.GetComponent<RectTransform>();
    overlayGroup = rootGo.GetComponent<CanvasGroup>();
    overlayRoot.SetParent(imagenUnidad.parent, false);
    overlayRoot.anchorMin = new Vector2(0.5f, 0.5f);
    overlayRoot.anchorMax = new Vector2(0.5f, 0.5f);
    overlayRoot.pivot = new Vector2(0.5f, 0.5f);
    overlayGroup.interactable = false;
    overlayGroup.blocksRaycasts = false;
    overlayGroup.alpha = 1f;

    impactoAnillo = CrearImagen("ImpactAnillo", overlayRoot, spriteAnillo);
    impactoDestello = CrearImagen("ImpactDestello", overlayRoot, spriteSuave);
    for (int tipoDanio = PrimerTipoDanioElemental; tipoDanio <= UltimoTipoDanioElemental; tipoDanio++)
    {
      if (tipoDanio != 10)
      {
        Sprite sprite = tipoDanio == 8 ? spriteAnillo : (tipoDanio == 5 || tipoDanio == 6 || tipoDanio == 11 ? spriteGlint : spriteSuave);
        impactosBonusElementales[tipoDanio] = CrearImagen("ImpactoBonusElemental_" + tipoDanio, overlayRoot, sprite);
      }
    }
    missGlint = CrearImagen("MissGlint", overlayRoot, spriteGlint);
    salvacionGlow = CrearImagen("SalvacionGlow", overlayRoot, spriteSuave);
    salvacionAro = CrearImagen("SalvacionAro", overlayRoot, spriteAnillo);
    salvacionMarcaA = CrearImagen("SalvacionMarcaA", overlayRoot, spriteGlint);
    salvacionMarcaB = CrearImagen("SalvacionMarcaB", overlayRoot, spriteGlint);
    salvacionMarcaC = CrearImagen("SalvacionMarcaC", overlayRoot, spriteSuave);
    for (int i = 0; i < CantidadChispasResistenciaMagica; i++)
    {
      chispasResistenciaMagica[i] = CrearImagen("ChispaResistenciaMagica_" + i, overlayRoot, (i % 3 == 0) ? spriteGlint : spriteSuave);
    }

    overlayRoot.gameObject.SetActive(false);
  }

  private void ActualizarOverlayBase()
  {
    if (overlayRoot == null || imagenUnidad == null)
    {
      return;
    }

    Vector2 tamano = ObtenerTamanoUnidad();
    overlayRoot.anchoredPosition = ObtenerPosicionImpactoLocal();
    overlayRoot.localScale = imagenUnidad.localScale;
    overlayRoot.localEulerAngles = Vector3.zero;
    overlayRoot.sizeDelta = new Vector2(tamano.x * 0.6656f * EscalaImpacto, tamano.y * 0.7176f * EscalaImpacto);

    int sibling = imagenUnidad.GetSiblingIndex();
    int targetSibling = Mathf.Clamp(sibling + 1, 0, imagenUnidad.parent.childCount - 1);
    if (overlayRoot.GetSiblingIndex() != targetSibling)
    {
      overlayRoot.SetSiblingIndex(targetSibling);
    }

    if (overlayGroup != null)
    {
      overlayGroup.alpha = unidad != null ? unidad.ObtenerMultiplicadorAlphaVisual() : 1f;
    }
  }

  private void ActualizarImpacto()
  {
    if (impactoAnillo == null || impactoDestello == null)
    {
      return;
    }

    if (tiempoImpactoRestante <= 0f)
    {
      impactoAnillo.color = WithAlpha(impactoAnillo.color, 0f);
      impactoDestello.color = WithAlpha(impactoDestello.color, 0f);
      return;
    }

    tiempoImpactoRestante = Mathf.Max(0f, tiempoImpactoRestante - Time.unscaledDeltaTime);
    float duracion = Mathf.Max(0.01f, duracionImpactoActual);
    float n = 1f - (tiempoImpactoRestante / duracion);
    float fade = 1f - Mathf.SmoothStep(0f, 1f, n);
    Vector2 tamano = ObtenerTamanoUnidad();

    impactoAnillo.sprite = impactoGuardia ? spriteEscudo : spriteAnillo;

    float anchoBase = tamano.x * (impactoSalvacionFallida ? 0.32f : (impactoGuardia ? 0.24f : (impactoCritico ? 0.468f : 0.4056f))) * EscalaImpacto;
    float altoBase = tamano.y * (impactoSalvacionFallida ? 0.26f : (impactoGuardia ? 0.22f : (impactoCritico ? 0.4368f : 0.3536f))) * EscalaImpacto;
    float expansion = impactoSalvacionFallida ? 0.055f : (impactoGuardia ? 0.035f : (impactoCritico ? 0.14f : 0.1f));
    float giro = (impactoGuardia || impactoSalvacionFallida) ? 0f : (tipoImpacto <= 3 ? -10f : 0f);
    float alphaAnillo = impactoSalvacionFallida ? 0.053f : (impactoGuardia ? 0.34f : (impactoCritico ? 0.153f : 0.095625f));
    float alphaDestello = impactoSalvacionFallida ? 0.067f : (impactoGuardia ? 0f : (impactoCritico ? 0.19125f : 0.1275f));

    ConfigurarImagen(
      impactoAnillo,
      Vector2.zero,
      new Vector2(anchoBase * (1f + (n * expansion)), altoBase * (1f + (n * expansion))),
      WithAlpha(colorImpacto, fade * alphaAnillo));
    impactoAnillo.rectTransform.localEulerAngles = new Vector3(0f, 0f, giro);

    ConfigurarImagen(
      impactoDestello,
      Vector2.zero,
      new Vector2(tamano.x * (impactoSalvacionFallida ? 0.23f : (impactoGuardia ? 0.2f : (impactoCritico ? 0.3536f : 0.3016f))) * EscalaImpacto, tamano.y * (impactoSalvacionFallida ? 0.2f : (impactoGuardia ? 0.18f : (impactoCritico ? 0.3328f : 0.2704f))) * EscalaImpacto),
      WithAlpha(Color.Lerp(colorImpacto, Color.white, impactoCritico ? 0.28f : 0.14f), fade * alphaDestello));
  }

  private void ActualizarImpactosBonusElementales()
  {
    Vector2 tamano = ObtenerTamanoUnidad();
    float duracion = Mathf.Max(0.01f, duracionImpactoBonusElemental);

    for (int tipoDanio = PrimerTipoDanioElemental; tipoDanio <= UltimoTipoDanioElemental; tipoDanio++)
    {
      Image impacto = impactosBonusElementales[tipoDanio];
      if (impacto == null || tipoDanio == 10)
      {
        continue;
      }

      if (tiempoImpactoBonusElemental[tipoDanio] <= 0f)
      {
        OcultarImagen(impacto);
        continue;
      }

      tiempoImpactoBonusElemental[tipoDanio] = Mathf.Max(0f, tiempoImpactoBonusElemental[tipoDanio] - Time.unscaledDeltaTime);
      float n = 1f - (tiempoImpactoBonusElemental[tipoDanio] / duracion);
      float fade = 1f - Mathf.SmoothStep(0f, 1f, n);
      Vector2 posicion = Vector2.zero;
      Vector2 tamanoEfecto = new Vector2(tamano.x * 0.14f, tamano.y * 0.12f);
      float giro = 0f;
      Color color = ObtenerColorBonusElemental(tipoDanio);

      switch (tipoDanio)
      {
        case 4: // Fuego: ascua que se eleva.
          posicion = new Vector2(0f, tamano.y * (0.02f + (n * 0.12f)));
          tamanoEfecto *= 1f + (n * 0.35f);
          break;
        case 5: // Hielo: destello vertical y frio.
          posicion = new Vector2(-tamano.x * 0.08f, tamano.y * 0.04f);
          tamanoEfecto = new Vector2(tamano.x * 0.11f, tamano.y * 0.22f) * (1f + (n * 0.18f));
          giro = 90f;
          break;
        case 6: // Rayo: trazo diagonal breve.
          posicion = new Vector2(tamano.x * 0.07f, tamano.y * 0.03f);
          tamanoEfecto = new Vector2(tamano.x * 0.25f, tamano.y * 0.07f) * (1f + (n * 0.15f));
          giro = -38f;
          break;
        case 7: // Acido: salpicadura baja.
          posicion = new Vector2(tamano.x * 0.06f, -tamano.y * 0.09f);
          tamanoEfecto = new Vector2(tamano.x * 0.16f, tamano.y * 0.1f) * (1f + (n * 0.22f));
          break;
        case 8: // Arcano: aro concentrico.
          tamanoEfecto = new Vector2(tamano.x * 0.22f, tamano.y * 0.18f) * (1f + (n * 0.25f));
          giro = n * 45f;
          break;
        case 9: // Necro: halo tenue descendente.
          posicion = new Vector2(-tamano.x * 0.05f, -tamano.y * (0.01f + (n * 0.08f)));
          tamanoEfecto = new Vector2(tamano.x * 0.2f, tamano.y * 0.14f) * (1f + (n * 0.2f));
          break;
        case 11: // Divino: destello dorado vertical.
          posicion = new Vector2(0f, tamano.y * 0.06f);
          tamanoEfecto = new Vector2(tamano.x * 0.08f, tamano.y * 0.24f) * (1f + (n * 0.12f));
          giro = 90f;
          break;
      }

      ConfigurarImagen(impacto, posicion, tamanoEfecto, WithAlpha(color, fade * ObtenerIntensidadBonusElemental(tipoDanio)));
      impacto.rectTransform.localEulerAngles = new Vector3(0f, 0f, giro);
    }
  }

  private static Color ObtenerColorBonusElemental(int tipoDanio)
  {
    switch (tipoDanio)
    {
      case 4: return new Color(0.83f, 0.36f, 0.13f, 1f);
      case 5: return new Color(0.48f, 0.65f, 0.73f, 1f);
      case 6: return new Color(1f, 0.9f, 0.2f, 1f);
      case 7: return new Color(0.65f, 0.55f, 0.19f, 1f);
      case 8: return new Color(0.32f, 0.58f, 1f, 1f);
      case 9: return new Color(0.63f, 0.9f, 0.48f, 1f);
      case 11: return new Color(1f, 0.82f, 0.28f, 1f);
      default: return Color.white;
    }
  }

  private static float ObtenerIntensidadBonusElemental(int tipoDanio)
  {
    switch (tipoDanio)
    {
      case 4: return 0.24f;
      case 5: return 0.22f;
      case 6: return 0.25f;
      case 7: return 0.21f;
      case 8: return 0.2f;
      case 9: return 0.21f;
      case 11: return 0.24f;
      default: return 0.2f;
    }
  }

  private void ActualizarMissGlint()
  {
    if (missGlint == null)
    {
      return;
    }

    if (tiempoMissGlintRestante <= 0f)
    {
      missGlint.color = WithAlpha(missGlint.color, 0f);
      return;
    }

    tiempoMissGlintRestante = Mathf.Max(0f, tiempoMissGlintRestante - Time.unscaledDeltaTime);
    float duracion = Mathf.Max(0.01f, duracionMissGlint);
    float n = 1f - (tiempoMissGlintRestante / duracion);
    float fade = 1f - Mathf.SmoothStep(0f, 1f, n);
    Vector2 tamano = ObtenerTamanoUnidad();

    ConfigurarImagen(
      missGlint,
      Vector2.zero,
      new Vector2(tamano.x * 0.24f, tamano.y * 0.4f),
      WithAlpha(new Color(0.97f, 0.98f, 1f, 1f), fade * 0.34f));
    missGlint.rectTransform.localEulerAngles = new Vector3(0f, 0f, -32f);
  }

  private void ActualizarResistenciaMagica()
  {
    if (chispasResistenciaMagica[0] == null)
    {
      return;
    }

    if (tiempoResistenciaMagicaRestante <= 0f)
    {
      for (int i = 0; i < CantidadChispasResistenciaMagica; i++)
      {
        OcultarImagen(chispasResistenciaMagica[i]);
      }
      return;
    }

    tiempoResistenciaMagicaRestante = Mathf.Max(0f, tiempoResistenciaMagicaRestante - Time.unscaledDeltaTime);
    float duracion = Mathf.Max(0.01f, duracionResistenciaMagica);
    float progreso = 1f - (tiempoResistenciaMagicaRestante / duracion);
    Vector2 tamano = ObtenerTamanoUnidad();
    float alturaCabeza = tamano.y * 0.42f; // la superposicion esta centrada en el punto de impacto (torso)
    Color tinte = new Color(0.51f, 0.61f, 0.62f, 1f);

    for (int i = 0; i < CantidadChispasResistenciaMagica; i++)
    {
      Image chispa = chispasResistenciaMagica[i];
      Vector4 p = paramsChispaRM[i];
      float t = Mathf.Clamp01((progreso - p.y) / Mathf.Max(0.05f, 0.65f));
      if (progreso < p.y || t >= 1f)
      {
        OcultarImagen(chispa);
        continue;
      }

      float desvanecer = Mathf.Sin(t * Mathf.PI);          // aparece y se desvanece
      float escala = Mathf.Lerp(1f, 0.35f, t);
      Vector2 posicion = new Vector2(
        tamano.x * (p.x + p.z * t),
        alturaCabeza + tamano.y * p.w * t);
      float lado = tamano.x * tamanoChispaRM[i] * escala;
      bool esGlint = chispa.sprite == spriteGlint;

      ConfigurarImagen(
        chispa,
        posicion,
        esGlint ? new Vector2(lado * 0.8f, lado * 1.5f) : new Vector2(lado, lado),
        WithAlpha(tinte, desvanecer * intensidadResistenciaMagica));
      chispa.rectTransform.localEulerAngles = esGlint ? new Vector3(0f, 0f, (i * 37f) % 60f - 30f) : Vector3.zero;
    }
  }

  private void ActualizarSalvacion()
  {
    if (salvacionGlow == null
      || salvacionAro == null
      || salvacionMarcaA == null
      || salvacionMarcaB == null
      || salvacionMarcaC == null)
    {
      return;
    }

    if (tiempoSalvacionRestante <= 0f)
    {
      OcultarImagen(salvacionGlow);
      OcultarImagen(salvacionAro);
      OcultarImagen(salvacionMarcaA);
      OcultarImagen(salvacionMarcaB);
      OcultarImagen(salvacionMarcaC);
      return;
    }

    tiempoSalvacionRestante = Mathf.Max(0f, tiempoSalvacionRestante - Time.unscaledDeltaTime);
    float duracion = Mathf.Max(0.01f, duracionSalvacionActual);
    float n = 1f - (tiempoSalvacionRestante / duracion);

    switch (tipoSalvacion)
    {
      case SalvacionReflejos:
        ActualizarSalvacionReflejos(n);
        break;
      case SalvacionMental:
        ActualizarSalvacionMental(n);
        break;
      case SalvacionFortaleza:
      default:
        ActualizarSalvacionFortaleza(n);
        break;
    }
  }

  private void ActualizarSalvacionMental(float n)
  {
    Vector2 tamano = ObtenerTamanoUnidad();
    Vector2 centro = ObtenerPosicionSalvacionLocal();
    float ancho = Mathf.Max(24f, tamano.x * 0.5f) * 0.8f;
    float alto = Mathf.Max(8f, tamano.y * 0.14f);
    float fade = 1f - SmoothStep01(0.08f, 1f, n);
    float disolver = 1f + (n * 0.34f);
    float t = Time.unscaledTime;
    float pulso = Mathf.Abs(Mathf.Sin((t * 8.2f) + faseSalvacion));
    float orbitaX = ancho * Mathf.Lerp(0.16f, 0.34f, n);
    float orbitaY = alto * Mathf.Lerp(0.45f, 0.82f, n);
    Color baseColor = new Color(0.58f, 0.68f, 0.69f, 1f);
    Color auraColor = new Color(0.33f, 0.31f, 0.42f, 1f);

    ConfigurarImagen(
      salvacionGlow,
      centro + new Vector2(0f, 1.4f + (n * 4f)),
      new Vector2(ancho * 1.22f, alto * 1.82f) * disolver,
      WithAlpha(auraColor, fade * Mathf.Lerp(0.12f, 0.05f, n)));

    ConfigurarImagen(
      salvacionAro,
      centro,
      new Vector2(ancho, alto) * (0.92f + (pulso * 0.05f) + (n * 0.2f)),
      WithAlpha(baseColor, fade * Mathf.Lerp(0.48f, 0.12f, n)));
    salvacionAro.rectTransform.localEulerAngles = new Vector3(0f, 0f, 0f);

    ConfigurarImagen(
      salvacionMarcaA,
      centro + new Vector2(Mathf.Cos(faseSalvacion + (n * 4.4f)) * orbitaX, Mathf.Sin(faseSalvacion + (n * 4.4f)) * orbitaY),
      new Vector2(ancho * 0.18f, alto * 0.9f),
      WithAlpha(new Color(0.67f, 0.74f, 0.77f, 1f), fade * 0.34f));
    salvacionMarcaA.rectTransform.localEulerAngles = new Vector3(0f, 0f, -26f);

    ConfigurarImagen(
      salvacionMarcaB,
      centro + new Vector2(Mathf.Cos(faseSalvacion + 2.2f + (n * 3.7f)) * (orbitaX * 0.84f), Mathf.Sin(faseSalvacion + 2.2f + (n * 3.7f)) * (orbitaY * 0.92f)),
      new Vector2(ancho * 0.14f, alto * 0.72f),
      WithAlpha(new Color(0.49f, 0.57f, 0.66f, 1f), fade * 0.28f));
    salvacionMarcaB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 24f);

    ConfigurarImagen(
      salvacionMarcaC,
      centro + new Vector2(Mathf.Cos(faseSalvacion + 4.1f + (n * 3.2f)) * (orbitaX * 0.72f), Mathf.Sin(faseSalvacion + 4.1f + (n * 3.2f)) * (orbitaY * 0.82f)),
      Vector2.one * Mathf.Max(4f, tamano.x * 0.05f) * (1f + (n * 0.2f)),
      WithAlpha(new Color(0.73f, 0.76f, 0.78f, 1f), fade * 0.26f));
  }

  private void ActualizarSalvacionReflejos(float n)
  {
    Vector2 tamano = ObtenerTamanoUnidad();
    Vector2 centro = ObtenerPosicionSalvacionLocal();
    float fade = 1f - SmoothStep01(0.18f, 1f, n);
    float ancho = Mathf.Max(20f, tamano.x * 0.36f);
    float alto = Mathf.Max(12f, tamano.y * 0.2f);
    Color colorPrincipal = new Color(0.33f, 0.59f, 0.51f, 1f);

    ConfigurarImagen(
      salvacionGlow,
      centro + new Vector2(ancho * Mathf.Lerp(-0.12f, 0.16f, n), 0f),
      new Vector2(ancho * 0.72f, alto * 0.66f),
      WithAlpha(colorPrincipal, fade * 0.12f));

    OcultarImagen(salvacionAro);

    ConfigurarImagen(
      salvacionMarcaA,
      centro + new Vector2(Mathf.Lerp(-ancho * 0.32f, ancho * 0.22f, n), Mathf.Lerp(-alto * 0.08f, alto * 0.08f, n)),
      new Vector2(ancho * 0.88f, alto * 0.2f),
      WithAlpha(colorPrincipal, fade * 0.46f));
    salvacionMarcaA.rectTransform.localEulerAngles = new Vector3(0f, 0f, -24f);

    ConfigurarImagen(
      salvacionMarcaB,
      centro + new Vector2(Mathf.Lerp(ancho * 0.24f, -ancho * 0.12f, n), Mathf.Lerp(alto * 0.12f, -alto * 0.1f, n)),
      new Vector2(ancho * 0.62f, alto * 0.16f),
      WithAlpha(new Color(0.61f, 0.71f, 0.67f, 1f), fade * 0.34f));
    salvacionMarcaB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 28f);

    ConfigurarImagen(
      salvacionMarcaC,
      centro + new Vector2(ancho * Mathf.Lerp(0.06f, 0.28f, n), alto * Mathf.Lerp(-0.06f, 0.1f, n)),
      Vector2.one * Mathf.Max(3f, tamano.x * 0.035f),
      WithAlpha(new Color(0.57f, 0.68f, 0.61f, 1f), fade * 0.28f));
  }

  private void ActualizarSalvacionFortaleza(float n)
  {
    Vector2 tamano = ObtenerTamanoUnidad();
    Vector2 centro = ObtenerPosicionSalvacionLocal();
    float fadeIn = SmoothStep01(0f, 0.22f, n);
    float fadeOut = 1f - SmoothStep01(0.42f, 1f, n);
    float fade = fadeIn * fadeOut;
    float ancho = Mathf.Max(15.4f, tamano.x * 0.294f) * 0.65f;
    float alto = Mathf.Max(7f, tamano.y * 0.112f) * 0.65f;
    Color colorPrincipal = new Color(0.46f, 0.56f, 0.34f, 1f);
    Color colorSecundario = new Color(0.76f, 0.58f, 0.32f, 1f);

    ConfigurarImagen(
      salvacionGlow,
      centro + new Vector2(0f, alto * 0.02f),
      new Vector2(ancho * 1.05f, alto * 1.24f) * (0.9f + (n * 0.14f)),
      WithAlpha(colorPrincipal, fade * 0.12f));

    ConfigurarImagen(
      salvacionAro,
      centro,
      new Vector2(ancho, alto) * (0.86f + (n * 0.12f)),
      WithAlpha(Color.Lerp(colorPrincipal, colorSecundario, 0.34f), fade * 0.36f));
    salvacionAro.rectTransform.localEulerAngles = new Vector3(0f, 0f, 0f);

    ConfigurarImagen(
      salvacionMarcaA,
      centro + new Vector2(-ancho * 0.18f, alto * 0.02f),
      new Vector2(ancho * 0.32f, alto * 0.12f),
      WithAlpha(colorSecundario, fade * 0.28f));
    salvacionMarcaA.rectTransform.localEulerAngles = new Vector3(0f, 0f, -42f);

    ConfigurarImagen(
      salvacionMarcaB,
      centro + new Vector2(ancho * 0.18f, alto * 0.02f),
      new Vector2(ancho * 0.32f, alto * 0.12f),
      WithAlpha(colorSecundario, fade * 0.28f));
    salvacionMarcaB.rectTransform.localEulerAngles = new Vector3(0f, 0f, 42f);

    ConfigurarImagen(
      salvacionMarcaC,
      centro,
      Vector2.one * Mathf.Max(4f, tamano.x * 0.045f) * 0.65f * (0.8f + (n * 0.12f)),
      WithAlpha(new Color(0.72f, 0.73f, 0.56f, 1f), fade * 0.22f));
  }

  private void OcultarOverlay()
  {
    if (overlayRoot != null && overlayRoot.gameObject.activeSelf)
    {
      overlayRoot.gameObject.SetActive(false);
    }
  }

  private Vector2 ObtenerTamanoUnidad()
  {
    if (imagenUnidad == null)
    {
      return new Vector2(72f, 96f);
    }

    Vector2 tamano = imagenUnidad.rect.size;
    if (tamano.x < 1f || tamano.y < 1f)
    {
      tamano = imagenUnidad.sizeDelta;
    }
    if (tamano.x < 1f || tamano.y < 1f)
    {
      tamano = new Vector2(72f, 96f);
    }

    return tamano;
  }

  private Vector2 ObtenerPosicionImpactoLocal()
  {
    if (imagenUnidad == null)
    {
      return Vector2.zero;
    }

    RectTransform parent = overlayRoot != null ? overlayRoot.parent as RectTransform : imagenUnidad.parent as RectTransform;
    if (parent == null)
    {
      return imagenUnidad.anchoredPosition;
    }

    Transform puntoBase = unidad != null ? unidad.puntoEntrante : null;
    if (puntoBase == null)
    {
      return imagenUnidad.anchoredPosition;
    }

    Canvas canvas = parent.GetComponentInParent<Canvas>();
    Camera eventCamera = ObtenerCanvasCamera(canvas);
    Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(eventCamera, puntoBase.position);
    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPosition, eventCamera, out Vector2 localPoint))
    {
      return localPoint;
    }

    return imagenUnidad.anchoredPosition;
  }

  private Vector2 ObtenerPosicionSalvacionLocal()
  {
    Vector2 tamano = ObtenerTamanoUnidad();
    if (imagenUnidad == null || overlayRoot == null)
    {
      return new Vector2(0f, tamano.y * 0.58f);
    }

    Vector2 posicionCabeza = imagenUnidad.anchoredPosition + new Vector2(0f, tamano.y * 0.58f);
    return posicionCabeza - overlayRoot.anchoredPosition;
  }

  private static Camera ObtenerCanvasCamera(Canvas canvas)
  {
    if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
    {
      return null;
    }

    if (canvas.worldCamera != null)
    {
      return canvas.worldCamera;
    }

    return Camera.main;
  }

  private static Color AjustarColorImpacto(Color color, int tipoDanio, bool guardia)
  {
    if (guardia)
    {
      return Color.Lerp(new Color(.42f,.46f,.47f,1f), color, .18f);
    }

    switch (tipoDanio)
    {
      case 4: return Color.Lerp(color, new Color(1f, 0.88f, 0.56f, 1f), 0.16f);
      case 5: return Color.Lerp(color, new Color(0.82f, 0.96f, 1f, 1f), 0.18f);
      case 6: return Color.Lerp(color, Color.white, 0.2f);
      case 8: return Color.Lerp(color, new Color(0.78f, 0.9f, 1f, 1f), 0.12f);
      case 9: return Color.Lerp(color, new Color(0.9f, 1f, 0.78f, 1f), 0.1f);
      case 11: return Color.Lerp(color, new Color(1f, 0.97f, 0.72f, 1f), 0.22f);
      default: return color;
    }
  }

  private static void AsegurarSprites()
  {
    if (spriteSuave == null)
    {
      texturaSuave = CrearTexturaRadial(128, 0f, 0.58f, false);
      spriteSuave = CrearSprite(texturaSuave);
    }

    if (spriteAnillo == null)
    {
      texturaAnillo = CrearTexturaAnillo(128, 0.46f, 0.78f);
      spriteAnillo = CrearSprite(texturaAnillo);
    }

    if (spriteEscudo == null)
    {
      texturaEscudo = CrearTexturaEscudo(96);
      spriteEscudo = CrearSprite(texturaEscudo);
    }

    if (spriteGlint == null)
    {
      texturaGlint = CrearTexturaGlint(96, 48);
      spriteGlint = CrearSprite(texturaGlint);
    }
  }

  private static Image CrearImagen(string nombre, RectTransform parent, Sprite sprite)
  {
    GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
    RectTransform rect = go.GetComponent<RectTransform>();
    rect.SetParent(parent, false);
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);

    Image image = go.GetComponent<Image>();
    image.sprite = sprite;
    image.raycastTarget = false;
    image.preserveAspect = false;
    image.color = new Color(1f, 1f, 1f, 0f);
    return image;
  }

  private static void ConfigurarImagen(Image image, Vector2 posicion, Vector2 tamano, Color color)
  {
    if (image == null)
    {
      return;
    }

    RectTransform rect = image.rectTransform;
    rect.anchoredPosition = posicion;
    rect.sizeDelta = tamano;
    image.color = color;
  }

  private static void OcultarImagen(Image image)
  {
    if (image != null)
    {
      image.color = WithAlpha(image.color, 0f);
    }
  }

  private static Texture2D CrearTexturaRadial(int size, float innerRadius, float outerRadius, bool invert)
  {
    Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
    texture.wrapMode = TextureWrapMode.Clamp;
    texture.filterMode = FilterMode.Bilinear;

    Color[] pixels = new Color[size * size];
    Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
    float maxRadius = size * 0.5f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float distance = Vector2.Distance(new Vector2(x, y), center) / maxRadius;
        float normalized = Mathf.InverseLerp(innerRadius, outerRadius, distance);
        float alpha = invert ? normalized : 1f - normalized;
        pixels[(y * size) + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
      }
    }

    texture.SetPixels(pixels);
    texture.Apply();
    return texture;
  }

  private static Texture2D CrearTexturaAnillo(int size, float innerRadius, float outerRadius)
  {
    Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
    texture.wrapMode = TextureWrapMode.Clamp;
    texture.filterMode = FilterMode.Bilinear;

    Color[] pixels = new Color[size * size];
    Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
    float maxRadius = size * 0.5f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float distance = Vector2.Distance(new Vector2(x, y), center) / maxRadius;
        float outer = 1f - Mathf.InverseLerp(innerRadius, outerRadius, distance);
        float inner = 1f - Mathf.InverseLerp(0f, innerRadius, distance);
        float alpha = Mathf.Clamp01(outer - inner);
        pixels[(y * size) + x] = new Color(1f, 1f, 1f, alpha);
      }
    }

    texture.SetPixels(pixels);
    texture.Apply();
    return texture;
  }

  private static Texture2D CrearTexturaEscudo(int size)
  {
    Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
    texture.wrapMode = TextureWrapMode.Clamp;
    texture.filterMode = FilterMode.Point;

    Vector2[] vertices =
    {
      new Vector2(-0.7f, 0.58f),
      new Vector2(0.7f, 0.58f),
      new Vector2(0.7f, 0.15f),
      new Vector2(0.48f, -0.36f),
      new Vector2(0f, -0.72f),
      new Vector2(-0.48f, -0.36f),
      new Vector2(-0.7f, 0.15f)
    };

    Color[] pixels = new Color[size * size];
    Vector2 centro = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
    float radio = size * 0.5f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        Vector2 punto = (new Vector2(x, y) - centro) / radio;
        float distanciaBorde = float.MaxValue;
        for (int i = 0; i < vertices.Length; i++)
        {
          Vector2 inicio = vertices[i];
          Vector2 fin = vertices[(i + 1) % vertices.Length];
          Vector2 segmento = fin - inicio;
          float t = Mathf.Clamp01(Vector2.Dot(punto - inicio, segmento) / Mathf.Max(0.0001f, segmento.sqrMagnitude));
          distanciaBorde = Mathf.Min(distanciaBorde, Vector2.Distance(punto, inicio + (segmento * t)));
        }

        bool dentro = PuntoDentroPoligono(punto, vertices);
        float alpha = dentro ? Mathf.Clamp01((0.105f - distanciaBorde) / 0.025f) : 0f;
        pixels[(y * size) + x] = new Color(1f, 1f, 1f, alpha);
      }
    }

    texture.SetPixels(pixels);
    texture.Apply();
    return texture;
  }

  private static bool PuntoDentroPoligono(Vector2 punto, Vector2[] vertices)
  {
    bool dentro = false;
    for (int i = 0, j = vertices.Length - 1; i < vertices.Length; j = i++)
    {
      bool cruza = ((vertices[i].y > punto.y) != (vertices[j].y > punto.y))
        && (punto.x < ((vertices[j].x - vertices[i].x) * (punto.y - vertices[i].y) / (vertices[j].y - vertices[i].y)) + vertices[i].x);
      if (cruza)
      {
        dentro = !dentro;
      }
    }

    return dentro;
  }

  private static Texture2D CrearTexturaGlint(int width, int height)
  {
    Texture2D texture = new Texture2D(width, height, TextureFormat.ARGB32, false);
    texture.wrapMode = TextureWrapMode.Clamp;
    texture.filterMode = FilterMode.Bilinear;

    Color[] pixels = new Color[width * height];
    float centerX = (width - 1) * 0.5f;
    float centerY = (height - 1) * 0.5f;

    for (int y = 0; y < height; y++)
    {
      for (int x = 0; x < width; x++)
      {
        float nx = Mathf.Abs((x - centerX) / Mathf.Max(1f, centerX));
        float ny = Mathf.Abs((y - centerY) / Mathf.Max(1f, centerY));
        float horizontal = 1f - Mathf.Clamp01(nx);
        float vertical = 1f - Mathf.Clamp01(ny);
        float alpha = Mathf.Pow(horizontal, 3.4f) * Mathf.Pow(vertical, 1.1f);
        pixels[(y * width) + x] = new Color(1f, 1f, 1f, alpha);
      }
    }

    texture.SetPixels(pixels);
    texture.Apply();
    return texture;
  }

  private static Sprite CrearSprite(Texture2D texture)
  {
    return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
  }

  private static Color WithAlpha(Color color, float alpha)
  {
    color.a = Mathf.Clamp01(alpha);
    return color;
  }

  private static float SmoothStep01(float desde, float hasta, float valor)
  {
    return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(desde, hasta, valor));
  }
}
