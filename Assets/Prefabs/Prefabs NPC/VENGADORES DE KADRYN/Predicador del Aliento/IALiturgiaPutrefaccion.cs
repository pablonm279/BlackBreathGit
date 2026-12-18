using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class IALiturgiaPutrefaccion : IAHabilidad
{
  const int TipoDanioNecrotico = 9;
  const int DadosCantidad = 1;
  const int DadosCaras = 2;
  const int DificultadSalvacion = 15;
  const int ReduccionDefensa = 2;
  const int ReduccionArmadura = 2;
  const int ReduccionResistenciaNecro = 3; // puntos: -15% (1 punto = 5%)
  const int DuracionPutrefaccion = 2;

  void Awake()
  {
    nombre = "Liturgia de la Putrefacción";
    Usuario = gameObject;
    scEstaUnidad = Usuario.GetComponent<Unidad>();
    hAncho = 2;
    esMelee = false;
    hAlcance = 4;
    hCooldownMax = 3;
    esHostil = true;
    origenMagico = true; //Resistencia Mágica: la RM del objetivo puede anular toda la aplicación
    prioridad = 5;
    costoAP = 3;
    afectaObstaculos = false;

    hActualCooldown = 0;
  }

  void Start()
  {
    prioridad = 5;
  }

  public async override Task ActivarHabilidad()
  {
    if (scEstaUnidad == null)
    {
      scEstaUnidad = Usuario.GetComponent<Unidad>();
    }

    object objetivo = EstablecerObjetivoPrioritario();
    if (objetivo == null)
    {
      return;
    }

    scEstaUnidad.CambiarAPActual(-costoAP);
    scEstaUnidad.ReproducirAnimacionHabilidadNoHostil();
      SecuenciaNPC.De(scEstaUnidad)?.Lanzar("Liturgia", .6f);
    PrepararInicioAnimacion(null, objetivo);

    await BattleManager.DelayCombateAsync(600);

    hActualCooldown = hCooldownMax;
    AplicarEfectosHabilidad(objetivo);

    await BattleManager.DelayCombateAsync(250);
  }

  public override void EjecutarEfectosHabilidad(object obj)
  {
    if (!(obj is Unidad objetivo))
    {
      return;
    }

    PutrefaccionKadrynFx.Crear(objetivo);

    float danio = TiradaDeDados.TirarDanio(scEstaUnidad, DadosCantidad, DadosCaras);
    danio = danio / 100f * (100 + scEstaUnidad.mod_DanioPorcentaje);
    objetivo.RecibirDanio(danio, TipoDanioNecrotico, false, scEstaUnidad);

    bool noSeSalva = objetivo.TiradaSalvacion(3, DificultadSalvacion);
    if (!noSeSalva)
    {
      return;
    }

    Buff putrefaccion = new Buff
    {
      buffNombre = "Putrefacción",
   //   buffDescr = TRADU.i.Traducir("Sus defensas se corroen por el Aliento Negro."),
      boolfDebufftBuff = false,
      cantDefensa = -ReduccionDefensa,
      cantArmadura = -ReduccionArmadura,
      cantResNec = -ReduccionResistenciaNecro,
      DuracionBuffRondas = DuracionPutrefaccion,
      esBuffVisibleUI = true,
      esRemovible = true,
      esStackeable = false
    };

    putrefaccion.AplicarBuff(objetivo);
    Buff copia = ComponentCopier.CopyComponent(putrefaccion, objetivo.gameObject);
    copia.esStackeable = false;

    BattleManager.Instance?.EscribirLog($"{objetivo.uNombre} {TRADU.i.Traducir("es presa de la Putrefacción.")}");
  }

  public override object EstablecerObjetivoPrioritario()
  {
    Unidad unidadPropia = scEstaUnidad ?? gameObject.GetComponent<Unidad>();
    if (unidadPropia == null)
    {
      return null;
    }

    List<Unidad> unidades = objPosibles.OfType<Unidad>()
      .OrderBy(u => u.CasillaPosicion.posX)
      .ThenBy(u => Mathf.Abs(u.CasillaPosicion.posY - unidadPropia.CasillaPosicion.posY))
      .ToList();

    return unidades.FirstOrDefault();
  }
}

// Venas necróticas, ampollas y goteo sobre la víctima.
public sealed class PutrefaccionKadrynFx : GraficoBosqueFx
{
  const float Duracion = 2.45f;

  public static void Crear(Unidad unidad)
  {
    if (!unidad || !unidad.gameObject.activeInHierarchy) return;
    EnemigoSoporteVfx.Liturgia(unidad);
    SobreUnidad<PutrefaccionKadrynFx>(unidad.transform, unidad, 3);
  }

  protected override void Update()
  {
    base.Update();
    if (tiempo >= Duracion) Destroy(canvas.gameObject);
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    float entrada = Mathf.SmoothStep(0f, 1f, tiempo / .16f);
    float velo = entrada * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, Duracion, tiempo)));

    for (int i = 0; i < 8; i++)
    {
      float lado = i % 2 == 0 ? 1f : -1f;
      float u = Mathf.Repeat(tiempo * (.34f + .024f * i) + i * .618f, 1f);
      float x = lado * (.09f + .15f * u + .07f * Mathf.Sin(i * 2.4f + u * 5f));
      Vector2 p = new Vector2(x, .43f - .85f * u);
      float ancho = .16f + .11f * u + .045f * Mathf.Cos(i * 4f);
      Vector2 eje = new Vector2(lado, .48f * Mathf.Sin(i + u * 4f)).normalized * ancho;
      Estampa(vh, Humo, p, eje, ancho * 1.53f, new Color(.82f, .9f, 1f, .34f * velo * Mathf.Sin(Mathf.PI * u)));
    }

    // La infección avanza desde el pecho. Cada brote se hincha y se rompe a su ritmo.
    Vector2 foco = new Vector2(-.035f, .055f);
    for (int i = 0; i < brotes.Length; i++)
    {
      Vector2 p = brotes[i];
      float edad = tiempo - .07f * i;
      if (edad <= 0f) continue;
      float avance = Mathf.SmoothStep(0f, 1f, edad / .42f);
      Vector2 d = p - foco;
      Vector2 n = new Vector2(-d.y, d.x).normalized;
      Vector2 a = foco;
      for (int j = 1; j <= 7; j++)
      {
        float t = j / 7f;
        Vector2 b = foco + d * t + n * (.028f * Mathf.Sin(3.7f * i + 4.8f * j) * Mathf.Sin(t * Mathf.PI));
        float tramo = Mathf.Clamp01(avance * 7f - j + 1f);
        if (tramo <= 0f) break;
        float grosor = Mathf.Lerp(.021f, .009f, t);
        Vena(vh, a, Vector2.Lerp(a, b, tramo), grosor, velo);
        if (j == 3 || j == 5)
        {
          float lado = j == 3 ? 1f : -1f;
          Vector2 rama = d * .25f + n * (.067f * lado);
          Vena(vh, a, a + rama * Mathf.Clamp01((avance - t) * 5f), grosor * .58f, velo);
        }
        a = b;
      }
    }

    Ampolla(vh, foco, .069f, tiempo, velo);
    for (int i = 0; i < brotes.Length; i++)
      Ampolla(vh, brotes[i], brotes[i].z, tiempo - .32f - .07f * i, velo);
  }

  // Posición y radio en alturas del objetivo.
  static readonly Vector3[] brotes =
  {
    new Vector3(-.17f, .27f, .048f), new Vector3(.15f, -.13f, .057f),
    new Vector3(.19f, .15f, .036f), new Vector3(-.12f, -.24f, .041f),
    new Vector3(-.25f, .015f, .033f), new Vector3(.045f, .32f, .026f),
    new Vector3(.025f, -.32f, .029f)
  };

  static void Vena(VertexHelper vh, Vector2 a, Vector2 b, float radio, float alpha)
  {
    Vector2 d = b - a;
    if (d.sqrMagnitude < .000001f) return;
    Vector2 n = new Vector2(-d.y, d.x).normalized * radio;
    int inicio = vh.currentVertCount;
    Vector2 blanco = UV(444, 247);
    Color sombra = new Color(.065f, .032f, .08f, .94f * alpha);
    Color bilis = new Color(.57f, .74f, .19f, .78f * alpha);
    vh.AddVert(a - n, sombra, blanco);
    vh.AddVert(a + n, sombra, blanco);
    vh.AddVert(b + .6f * n, sombra, blanco);
    vh.AddVert(b - .6f * n, sombra, blanco);
    vh.AddTriangle(inicio, inicio + 1, inicio + 2);
    vh.AddTriangle(inicio, inicio + 2, inicio + 3);
    vh.AddVert(a - .18f * n, bilis, blanco);
    vh.AddVert(a + .78f * n, bilis, blanco);
    vh.AddVert(b + .47f * n, bilis, blanco);
    vh.AddVert(b - .08f * n, bilis, blanco);
    vh.AddTriangle(inicio + 4, inicio + 5, inicio + 6);
    vh.AddTriangle(inicio + 4, inicio + 6, inicio + 7);
  }

  static void Ampolla(VertexHelper vh, Vector2 p, float radio, float edad, float alpha)
  {
    if (edad <= 0f) return;
    float rotura = Mathf.Clamp01((edad - .57f - 3f * radio) / .64f);
    float r = radio * Mathf.SmoothStep(0f, 1f, edad / .48f) * (1f - Mathf.Clamp01(rotura * 7f));
    Color bilis = new Color(.72f, .91f, .23f, alpha);
    Color oscuro = new Color(.035f, .057f, .022f, alpha);
    if (r > .001f)
    {
      Mancha(vh, p, r * 2.6f, new Color(.38f, .55f, .06f, .52f * alpha), Color.clear);
      for (int j = 0; j < 3; j++)
      {
        float angulo = p.x * 34f + 1.1f * j;
        Vector2 satelite = p + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * (1.19f * r);
        float tam = r * (.52f - .12f * j);
        Mancha(vh, satelite, tam * 1.3f, oscuro, oscuro);
        Mancha(vh, satelite, tam, bilis, new Color(.22f, .34f, .03f, alpha));
      }
      Mancha(vh, p, r * 1.16f, oscuro, oscuro);
      Mancha(vh, p, r, new Color(.24f, .32f, .055f, alpha), bilis);
      Mancha(vh, p + new Vector2(.1f, -.13f) * r, r * .78f, oscuro, new Color(.26f, .42f, .045f, alpha));
      Mancha(vh, p + new Vector2(-.39f, .5f) * r, r * .23f, new Color(1f, 1f, .66f, alpha), bilis);
    }
    if (rotura <= 0f || rotura >= 1f) return;
    for (int i = -1; i <= 1; i++)
    {
      Vector2 gota = p + new Vector2(i * .11f, .13f - .09f * i) * rotura;
      gota.y -= (.28f + radio * 2f) * rotura * rotura;
      float tam = radio * (i == 0 ? .42f : .24f) * (1f - rotura * rotura);
      Vena(vh, gota, gota + Vector2.up * tam * 3f, tam * .63f, alpha);
      Mancha(vh, gota, tam, bilis, new Color(.36f, .57f, .065f, alpha));
    }
  }

  static void Mancha(VertexHelper vh, Vector2 centro, float radio, Color interior, Color exterior)
  {
    int inicio = vh.currentVertCount;
    Vector2 blanco = UV(444, 247);
    vh.AddVert(centro, interior, blanco);
    for (int i = 0; i <= 12; i++)
    {
      float a = i * Mathf.PI / 6f;
      float r = radio * (1f + .09f * Mathf.Sin(a * 3f + centro.x * 25f));
      Vector2 borde = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
      vh.AddVert(borde, exterior, blanco);
      if (i > 0) vh.AddTriangle(inicio, inicio + i, inicio + i + 1);
    }
  }
}


