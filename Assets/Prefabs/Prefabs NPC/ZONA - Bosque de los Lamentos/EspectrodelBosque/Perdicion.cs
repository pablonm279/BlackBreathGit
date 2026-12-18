using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class Perdicion : IAHabilidad
{
  [SerializeField] public int pPrioridad;

  [SerializeField] private int bonusAtaque;
  [SerializeField] private int XdDanio;
  [SerializeField] private int daniodX;
  [SerializeField] private int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano

  public GameObject VFXEstadoPrefab;
  object Objetivo;

  void Awake()
  {
    nombre = "Perdición";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 1;
    esMelee = false;
    hAlcance = 3;
    hCooldownMax = 4;
    esHostil = true;
    origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
    prioridad = pPrioridad;
    costoAP = 2;
    afectaObstaculos = true;

    hActualCooldown = UnityEngine.Random.Range(0, hCooldownMax + 1);

    bonusAtaque = 0;
    XdDanio = 0;
    daniodX = 0;
    tipoDanio = 0;
  }

  void Start()
  {
    hActualCooldown = UnityEngine.Random.Range(0, 4);
    prioridad = 55;
  }

  public async override Task ActivarHabilidad()
  {
    gameObject.GetComponent<Unidad>().CambiarAPActual(-costoAP);

    Objetivo = EstablecerObjetivoPrioritario();
    PrepararInicioAnimacion(null, Objetivo);
    SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Perdicion",1.3f);
    PerdicionEspectroObjetivoFx.Cargar(scEstaUnidad);

    hActualCooldown = hCooldownMax;

    await BattleManager.DelayCombateAsync(1300);
    AplicarEfectosHabilidad(Objetivo);
  }

  public override void EjecutarEfectosHabilidad(object obj)
  {
    if (!(obj is Unidad objetivo))
    {
      return;
    }

    if (!objetivo.TiradaSalvacion(3, 13))
    {
      return;
    }

    Buff buff = new Buff();
    buff.buffNombre = "Perdición";
    buff.boolfDebufftBuff = false;
    buff.DuracionBuffRondas = 3;
    buff.cantAPMax -= 1;
    buff.cantAtaque -= 2;
    buff.cantTsMental -= 2;
    buff.cantResNec = -10;
    buff.AplicarBuff(objetivo);

    buff.goVFX = PerdicionEspectroObjetivoFx.Crear(objetivo, VFXEstadoPrefab);
    VfxKit.AnilloSuelo(VfxKit.Pies(objetivo), EnemigoSoporteVfx.ColorNecro, 1.04f, .32f, .55f, .35f);

    ComponentCopier.CopyComponent(buff, objetivo.gameObject);
  }

  public override object EstablecerObjetivoPrioritario()
  {
    Unidad unidadDueña = gameObject.GetComponent<Unidad>();
    if (unidadDueña == null)
    {
      return null;
    }

    var unidades = objPosibles.OfType<Unidad>().ToList();
    for (int i = unidades.Count - 1; i >= 0; i--)
    {
      if (unidades[i].estado_inmovil > 0)
      {
        unidades.RemoveAt(i);
      }
    }

    var unidadesOrdenadas = unidades
      .OrderBy(unidad => unidad.CasillaPosicion.posX)
      .ThenBy(unidad => Mathf.Abs(unidad.CasillaPosicion.posY - unidadDueña.CasillaPosicion.posY))
      .ToList();

    return unidadesOrdenadas.Any() ? unidadesOrdenadas.LastOrDefault() : null;
  }
}

public sealed class PerdicionEspectroObjetivoFx : GraficoBosqueFx
{
  static readonly Color Alma = new Color32(171, 180, 192, 255);
  static readonly Color Lila = new Color32(137, 117, 157, 255);

  public static void Cargar(Unidad emisor)
  {
    Vector3 origen = VfxKit.Pecho(emisor, .63f);
    VfxKit.AnilloVertical(origen, Alma, .7f, .09f, .57f, .38f, .72f);
    VfxKit.Rafaga(origen, Alma, Lila, 10, new VfxKit.Particulas
    {
      radio = .38f, velMin = -.72f, velMax = -.48f, tamMin = .025f, tamMax = .065f,
      vidaMin = .38f, vidaMax = .63f, alphaPico = .56f, picoEn = .58f
    }, .69f);
  }

  public static GameObject Crear(Unidad unidad, GameObject prefab)
  {
    if (!unidad || !unidad.gameObject.activeInHierarchy) return null;
    // Cada aplicación conserva su propio goVFX y su audio. Solo se dibuja el sello más reciente.
    foreach (var marca in unidad.GetComponentsInChildren<PerdicionEspectroObjetivoFx>())
      marca.enabled = false;

    var fx = SobreUnidad<PerdicionEspectroObjetivoFx>(unidad.transform, unidad, 3);
    GameObject raiz = fx.canvas.gameObject;
    CopiarSonido(prefab, raiz);
    return raiz;
  }

  protected override void OnDestroy()
  {
    // Si se disipa la última aplicación antes que las demás, recuperar la marca anterior.
    if (enabled && objetivo != null && objetivo.gameObject.activeInHierarchy)
    {
      foreach (var otra in objetivo.GetComponentsInChildren<PerdicionEspectroObjetivoFx>())
      {
        if (otra == this) continue;
        otra.tiempo = tiempo;
        otra.enabled = true;
        break;
      }
    }
    base.OnDestroy();
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    float pulso = AccessibilitySettings.ReduceFlashes ? .5f : .5f + .5f * Mathf.Sin(tiempo * 2.5f);
    float golpe = 1f - Mathf.SmoothStep(0, 1, tiempo / .69f);
    float reposo = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.26f, .92f, tiempo));
    Vector2 centro = Vector2.Lerp(Vector2.up * .035f, new Vector2(.26f, .26f + .018f * Mathf.Sin(tiempo * 2.8f)), reposo);
    float escala = Mathf.Lerp(.485f + .05f * Mathf.Sin(Mathf.Clamp01(tiempo / .32f) * Mathf.PI),
      .22f + .01f * pulso, reposo);

    for (int i = 0; i < 10; i++)
    {
      float lado = i % 2 == 0 ? 1f : -1f;
      float u = Mathf.Repeat(tiempo * (.39f + .018f * i) + i * .618f, 1f);
      float fase = i * 2.4f + u * 5f;
      float ancho = .16f + .058f * u + .095f * golpe;
      float x = lado * (.22f + .085f * Mathf.Sin(fase) + golpe * .11f);
      Vector2 p = new Vector2(x, -.36f + .71f * u);
      Vector2 eje = new Vector2(lado, .42f * Mathf.Cos(fase)).normalized * ancho;
      Estampa(vh, Humo, p, eje, ancho * 1.48f, new Color(.91f,.85f,1f, Mathf.Sin(u * Mathf.PI) * (.18f + golpe * .23f)));
    }
    if (golpe > 0f)
    {
      for (int i = 0; i < 15; i++)
      {
        float a = i * 2.4f;
        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        Vector2 p = dir * (.12f + (1f - golpe) * (.32f + .11f * Mathf.Cos(i))) + Vector2.up * tiempo * .19f;
        Astilla(vh, p, dir * (.056f * golpe), .009f * golpe, new Color(.57f,.55f,.75f,golpe));
      }
    }
    float luz = .85f + .15f * pulso;
    Brillo(vh, centro, escala * .69f, .21f * luz);
    Estampa(vh, Craneo, centro, Vector2.right * escala, escala * 1.27f, new Color(.95f,.94f,1f,.63f + golpe * .15f));
    // Centros de las cuencas en el recorte del atlas.
    for (int lado = -1; lado <= 1; lado += 2)
    {
      Vector2 ojo = centro + new Vector2(.046f + lado * .121f, .267f) * escala;
      Brillo(vh, ojo, escala * .145f, .45f * luz);
      Brillo(vh, ojo, escala * .048f, .92f * luz);
    }
  }

  static void Brillo(VertexHelper vh, Vector2 centro, float radio, float intensidad)
  {
    int n = vh.currentVertCount;
    Vector2 blanco = UV(444, 247);
    vh.AddVert(centro, new Color(.83f,.90f,1f,intensidad), blanco);
    for (int i = 0; i <= 20; i++)
    {
      float a = i * Mathf.PI / 10f;
      Vector2 p = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radio;
      vh.AddVert(p, new Color(.58f,.58f,1f,0), blanco);
      if (i > 0) vh.AddTriangle(n, n+i, n+i+1);
    }
  }
}
