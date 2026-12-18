using UnityEngine;

/// <summary>Presentation only: ash, contact, provocation, and awarded luck.</summary>
[DisallowMultipleComponent]
public sealed class HadaCenizaVfx : MonoBehaviour
{
  static readonly Color Ceniza = new Color(.66f, .62f, .55f);
  static readonly Color Carbon = new Color(.37f, .34f, .31f);
  static readonly Color Hueso = new Color(.84f, .78f, .69f);
  static readonly Color Mala = new Color(.69f, .46f, .58f);
  static readonly Color Buena = new Color(.81f, .70f, .46f);
  static readonly Color Mofa = new Color(.66f, .57f, .48f);
  static readonly AudioClip[] clips = new AudioClip[7];
  Unidad unidad;
  AudioSource audioHada;
  float proximaCeniza;
  Vector3 ultimoPunto;
  bool tienePunto;
  int variacion;

  void Awake() => unidad = GetComponent<Unidad>();
  void OnEnable() { tienePunto = false; proximaCeniza = .24f; }
  void LateUpdate()
  {
    if (!unidad || unidad.HP_actual <= 0 || !BattleManager.Instance ||
        BattleManager.Instance.PausaCombateActiva) return;
    proximaCeniza -= Time.deltaTime;
    if (proximaCeniza > 0f) return;
    Vector3 ala = VfxKit.Pecho(unidad, .62f);
    float cas = VfxKit.Cas;
    Vector3 delta = tienePunto ? ala - ultimoPunto : Vector3.zero;
    bool movio = delta.sqrMagnitude > cas * cas * .025f;
    ultimoPunto = ala;
    tienePunto = true;
    proximaCeniza = movio ? .22f : .60f;
    Vector3 atras = movio ? -delta.normalized : Vector3.left * VfxKit.Frente(unidad);
    Vector3 punto = ala + atras * (.30f * cas) + Vector3.down * (.09f * cas);
    VfxKit.Rafaga(punto, Ceniza, Carbon, movio ? 3 : 2, new VfxKit.Particulas
    { radio=.075f, velMin=.10f, velMax=.24f, tamMin=.014f, tamMax=.030f, vidaMin=.36f,
      vidaMax=.64f, gravedad=.10f, alphaPico=.43f, picoEn=.19f, alFrente=false });
  }

  public static void Golpe(Unidad atacante, Unidad blanco, int resultado)
  {
    if (!atacante || !blanco || resultado <= 0) return;
    var efecto = atacante.GetComponent<HadaCenizaVfx>();
    if (!efecto) return;
    float frente = Direccion(atacante, blanco);
    Vector3 contacto = VfxKit.Pecho(blanco, .56f);
    contacto.x -= frente * .10f * VfxKit.Cas;
    float k = resultado >= 3 ? 1.23f : resultado == 1 ? .61f : 1f;
    VfxKit.Destello(contacto, Hueso, .05f, .21f * k, .12f, .59f);
    VfxKit.Rafaga(contacto, Ceniza, Hueso, Mathf.RoundToInt(6f * k), new VfxKit.Particulas
    { radio=.05f, velMin=.25f, velMax=.92f, tamMin=.020f, tamMax=.033f,
      vidaMin=.11f, vidaMax=.24f, gravedad=.50f, alphaPico=.75f, picoEn=.08f });
    efecto.Sonido(resultado >= 3 ? 1 : 0, resultado == 1 ? .53f : .74f);
  }

  public static void MalaSuerte(Unidad hada, Unidad blanco)
  {
    if (!Vigente(blanco)) return;
    MarcaSuerte(blanco, false);
    if (hada && hada.TryGetComponent<HadaCenizaVfx>(out var fx)) fx.Sonido(2, .56f);
  }

  public static void BuenaSuerte(Unidad hada, Unidad asesino)
  {
    if (!Vigente(asesino)) return;
    MarcaSuerte(asesino, true);
    // Reproduce en receptor: el objeto del hada puede desactivarse al terminar de morir.
    var audioReceptor = asesino.GetComponent<AudioSource>();
    AjustesAudio.ObtenerOAgregarAudioSource(asesino.gameObject, ref audioReceptor);
    Tocar(audioReceptor, 3, .57f);
  }

  public static void Burla(Unidad hada, Unidad blanco, bool provoco)
  {
    if (!Vigente(hada) || !hada.TryGetComponent<HadaCenizaVfx>(out var fx)) return;
    int voz = 4 + (fx.variacion++ % 3);
    fx.Sonido(voz, .66f);
    float cas = VfxKit.Cas;
    Vector3 boca = VfxKit.Pecho(hada, .77f) + Vector3.right * (Direccion(hada, blanco) * cas * .12f);
    VfxKit.AnilloVertical(boca, Mofa, .09f, .26f, .19f, .53f);
    if (provoco && Vigente(blanco))
      VfxKit.AnilloSuelo(VfxKit.Pies(blanco), Mofa, .20f, .57f, .35f, .55f);
  }

  static void MarcaSuerte(Unidad blanco, bool buena)
  {
    float cas = VfxKit.Cas;
    Vector3 borde = VfxKit.Pecho(blanco, .78f) - Vector3.right * (VfxKit.Frente(blanco) * cas * .28f);
    float signo = buena ? 1f : -1f;
    Color color = buena ? Buena : Mala;
    // Dos destellos pequenos que suben o bajan: nunca transferir sangre ni simular curacion.
    for (int i = 0; i < 2; i++)
    {
      Vector3 p = borde + new Vector3(i * cas * -.075f, signo * i * cas * .13f, 0f);
      VfxKit.Destello(p, color, .035f, .15f - .02f*i, .22f, .78f, .07f + i*.075f, .66f);
    }
    VfxKit.AnilloSuelo(VfxKit.Pies(blanco), color, buena ? .22f : .65f,
      buena ? .65f : .22f, .37f, .54f, .06f);
  }

  static bool Vigente(Unidad u) => u && u.HP_actual > 0 && u.gameObject.activeInHierarchy;
  static float Direccion(Unidad a, Unidad b)
  {
    if (a && b)
    {
      float dx = VfxKit.Pies(b).x - VfxKit.Pies(a).x;
      if (Mathf.Abs(dx) > .01f) return Mathf.Sign(dx);
    }
    return VfxKit.Frente(a);
  }

  void Sonido(int indice, float volumen)
  {
    if (!audioHada) audioHada = GetComponent<AudioSource>();
    AjustesAudio.ObtenerOAgregarAudioSource(gameObject, ref audioHada);
    Tocar(audioHada, indice, volumen);
  }

  static void Tocar(AudioSource fuente, int indice, float volumen)
  {
    if (!fuente) return;
    if (!clips[indice]) clips[indice] = Resources.Load<AudioClip>("Audio/HadaCeniza/" + Nombres[indice]);
    if (!clips[indice]) return;
    AjustesAudio.AplicarVolumenSfx(fuente);
    fuente.PlayOneShot(clips[indice], volumen);
  }

  static readonly string[] Nombres = { "Impacto", "ImpactoFuerte", "MalaSuerte", "BuenaSuerte", "BurlaA", "BurlaB", "BurlaC" };
}
