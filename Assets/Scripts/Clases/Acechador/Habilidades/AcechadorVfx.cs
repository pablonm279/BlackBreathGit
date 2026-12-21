using UnityEngine;

/// <summary>
/// VFX procedurales sutiles de las habilidades del Acechador. Paleta: sombra violeta, veneno verde y acero frio.
/// resultado: -1 pifia, 0 fallo, 1 roce, 2 golpe, 3 critico.
/// </summary>
public static class AcechadorVfx
{
  private static readonly Color Verde = new Color(0.5f, 0.9f, 0.3f);
  private static readonly Color VerdeOscuro = new Color(0.14f, 0.4f, 0.16f);
  private static readonly Color Violeta = new Color(0.55f, 0.28f, 0.75f);
  private static readonly Color Sombra = new Color(0.08f, 0.05f, 0.12f);
  private static readonly Color Carmesi = new Color(0.85f, 0.16f, 0.2f);
  private static readonly Color Acero = new Color(0.84f, 0.88f, 0.95f);
  private static readonly Color Humo = new Color(0.44f, 0.44f, 0.52f);
  private static readonly Color Paja = new Color(1f, 0.92f, 0.55f);

  private static float Fuerza(int resultado)
  {
    return resultado >= 3 ? 1.3f : (resultado == 1 ? 0.65f : 1f);
  }

  // ------------------------------------------------------------------ Espada corta desde sigilo

  internal static void ImpactoCorteEspadaBasica(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (!atacante || !objetivo || resultado <= 0) return;
    float k = Fuerza(resultado);
    float cas = VfxKit.Cas;
    float frente = VfxKit.Frente(atacante);
    Vector3 contacto = VfxKit.PuntoEntrada(objetivo);
    Vector3 diagonal = new Vector3(frente*0.38f, -0.26f, 0f)*cas*k;
    Color aceroMate = new Color(.66f,.64f,.59f);
    Color esquirla = new Color(.49f,.43f,.34f);
    VfxKit.Linea(contacto-diagonal*.6f, contacto+diagonal*.4f, aceroMate, .028f*k, .12f, .60f);
    VfxKit.Destello(contacto, aceroMate, .06f, .30f*k, .095f, .43f);
    VfxKit.Rafaga(contacto, aceroMate, esquirla, Mathf.RoundToInt(5*k), new VfxKit.Particulas
    {
      radio=.09f, velMin=.23f, velMax=.69f, tamMin=.014f, tamMax=.035f,
      vidaMin=.12f, vidaMax=.24f, alphaPico=.58f, gravedad=.32f
    });
  }

  internal static void ImpactoEspadaDesdeSigilo(Unidad objetivo, int resultado)
  {
    if (objetivo == null || resultado <= 0) return;
    float k = Fuerza(resultado);
    Vector3 punto = VfxKit.PuntoEntrada(objetivo);
    // El centro de acero se extingue antes que las astillas: peso sin fogonazo largo.
    VfxKit.Destello(punto, Acero, .075f, .48f * k, .11f, .65f, alargado: .72f);
    VfxKit.Rafaga(punto, Acero, Violeta, Mathf.RoundToInt(7 * k), new VfxKit.Particulas
    {
      radio = .028f, velMin = 1.05f, velMax = 2.35f, tamMin = .035f, tamMax = .061f,
      vidaMin = .105f, vidaMax = .19f, gravedad = 1.35f, alphaPico = .93f, picoEn = .04f
    });
    VfxKit.Rafaga(punto, Violeta, Sombra, Mathf.RoundToInt(4 * k), new VfxKit.Particulas
    {
      radio = .06f, velMin = .48f, velMax = 1.06f, tamMin = .041f, tamMax = .072f,
      vidaMin = .125f, vidaMax = .22f, gravedad = .7f, alphaPico = .52f, picoEn = .06f
    });
  }

  // ------------------------------------------------------------------ Disparo Envenenado

  /// <summary>Brillo toxico y goteo en el virote mientras vuela.</summary>
  public static void AdornarVirote(GameObject proyectil)
  {
    if (proyectil == null) { return; }

    float cas = VfxKit.Cas;
    float escala = Mathf.Max(0.01f, proyectil.transform.lossyScale.x);

    GameObject brillo = new GameObject("Veneno_Brillo");
    brillo.transform.SetParent(proyectil.transform, false);
    brillo.transform.localPosition = Vector3.zero;
    SpriteRenderer sr = brillo.AddComponent<SpriteRenderer>();
    sr.sprite = PosturaDefensivaVFX.ObtenerSpriteSuave();
    sr.sortingLayerID = 0;
    sr.color = new Color(Verde.r, Verde.g, Verde.b, 0.3f);
    brillo.AddComponent<MantenerRotacionMundo>();
    brillo.transform.localScale = new Vector3(cas * 0.4f / escala, cas * 0.14f / escala, 1f);

    GameObject gotasGo = new GameObject("Veneno_Gotas");
    gotasGo.transform.SetParent(proyectil.transform, false);
    gotasGo.transform.localPosition = Vector3.zero;
    ParticleSystem ps = GulekGulVfx.CrearSistema(gotasGo.transform, "Gotas", 2f, 30);
    var main = ps.main;
    main.loop = true;
    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
    main.startSpeed = new ParticleSystem.MinMaxCurve(0f, cas * 0.1f);
    main.startSize = new ParticleSystem.MinMaxCurve(cas * 0.015f, cas * 0.035f);
    main.startColor = new ParticleSystem.MinMaxGradient(Verde, VerdeOscuro);
    main.gravityModifier = 1.2f;
    var emision = ps.emission;
    emision.enabled = true;
    emision.rateOverTime = 28f;
    var forma = ps.shape;
    forma.shapeType = ParticleSystemShapeType.Sphere;
    forma.radius = cas * 0.03f;
    GulekGulVfx.AplicarGradiente(ps, Verde, 0.7f, 0.15f);
    ps.Play();
    GulekGulVfx.AlFrente(proyectil);
  }

  public static void DisparoEnvenenado(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    Vector3 punto = VfxKit.PuntoEntrada(objetivo);
    Vector3 pies = VfxKit.Pies(objetivo);

    if (resultado <= 0)
    {
      // El virote falla: unas gotas caen al suelo detras del objetivo.
      Vector3 atras = pies + new Vector3(VfxKit.Frente(atacante) * cas * 0.3f, cas * 0.1f, 0f);
      VfxKit.Rafaga(atras, Verde, VerdeOscuro, 3, new VfxKit.Particulas
      {
        radio = 0.08f, velMin = 0.1f, velMax = 0.4f, tamMin = 0.02f, tamMax = 0.04f,
        vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 1.6f, alphaPico = 0.5f
      });
      return;
    }

    float k = Fuerza(resultado);
    VfxKit.Destello(punto, Verde, 0.15f, 0.55f * k, 0.25f, 0.26f);
    VfxKit.AnilloSuelo(pies, Verde, 0.2f, 0.75f * k, 0.5f, 0.2f);
    VfxKit.Humo(punto, VerdeOscuro, Mathf.RoundToInt(4 * k), 0.12f, 0.16f, 0.3f, 0.3f, 0.1f);
    VfxKit.Rafaga(punto, Verde, VerdeOscuro, Mathf.RoundToInt(5 * k), new VfxKit.Particulas
    {
      radio = 0.07f, velMin = 0.3f, velMax = 0.9f, tamMin = 0.02f, tamMax = 0.045f,
      vidaMin = 0.35f, vidaMax = 0.6f, gravedad = 1.3f, alphaPico = 0.75f
    });
  }

  // ------------------------------------------------------------------ Corte Incapacitante

  public static void CorteIncapacitante(Unidad atacante, Unidad objetivo, int resultado)
  {
    if (objetivo == null) { return; }

    float cas = VfxKit.Cas;
    float esc = VfxKit.Esc(objetivo);
    Vector3 piernas = VfxKit.Pecho(objetivo, 0.28f);
    float frente = VfxKit.Frente(atacante);

    if (resultado <= 0)
    {
      // Tajo corto que pasa de largo y chispas de acero.
      VfxKit.Linea(piernas + new Vector3(-frente * cas * 0.15f, 0f, 0f), piernas + new Vector3(frente * cas * 0.3f, 0f, 0f), Acero, 0.025f, 0.16f, 0.28f);
      VfxKit.Rafaga(piernas, Acero, Humo, 2, new VfxKit.Particulas { radio = 0.05f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.015f, tamMax = 0.03f, vidaMin = 0.2f, vidaMax = 0.35f, gravedad = 1f, alphaPico = 0.6f });
      return;
    }

    float k = Fuerza(resultado);
    float mitad = cas * 0.45f * esc * k;
    // Tajo bajo (a las piernas): linea clara con halo carmesi.
    VfxKit.Linea(piernas + new Vector3(-mitad * frente, 0f, 0f), piernas + new Vector3(mitad * frente, 0f, 0f), Carmesi, 0.085f, 0.28f, 0.3f);
    VfxKit.Linea(piernas + new Vector3(-mitad * frente, 0f, 0f), piernas + new Vector3(mitad * frente, 0f, 0f), Acero, 0.036f, 0.22f, 0.95f);
    VfxKit.Rafaga(piernas, Carmesi, Sombra, Mathf.RoundToInt(4 * k), new VfxKit.Particulas
    {
      radio = 0.07f, velMin = 0.3f, velMax = 0.8f, tamMin = 0.02f, tamMax = 0.04f,
      vidaMin = 0.3f, vidaMax = 0.55f, gravedad = 1.5f, alphaPico = 0.7f
    });
  }

  // ------------------------------------------------------------------ Distraer

  internal static void Distraer(Unidad objetivo, bool aplicado)
  {
    if (objetivo == null || objetivo.HP_actual <= 0f) return;
    var raiz=new GameObject(aplicado ? "Distraer_Atencion" : "Distraer_Amague");
    raiz.AddComponent<AmagueDistraerFx>().Configurar(objetivo,aplicado);
  }

  // ------------------------------------------------------------------ Bomba de Humo y Abrojos (por casilla)

  public static void BombaDeHumo(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Humo, 0.2f, 1.0f, 0.7f, 0.2f, retraso);
    VfxKit.Humo(suelo + new Vector3(0f, VfxKit.Cas * 0.2f, 0f), Humo, 6, 0.22f, 0.3f, 0.55f, 0.32f, 0.12f, retraso);
  }

  public static void ArrojarAbrojos(Casilla casilla, float retraso)
  {
    if (casilla == null) { return; }

    Vector3 suelo = casilla.transform.position;
    VfxKit.AnilloSuelo(suelo, Acero, 0.15f, 0.65f, 0.4f, 0.18f, retraso);
    VfxKit.Rafaga(suelo + new Vector3(0f, VfxKit.Cas * 0.35f, 0f), Acero, Humo, 4, new VfxKit.Particulas
    {
      radio = 0.1f, velMin = 0.2f, velMax = 0.7f, tamMin = 0.015f, tamMax = 0.03f,
      vidaMin = 0.3f, vidaMax = 0.5f, gravedad = 2.2f, alphaPico = 0.8f
    }, retraso);
  }
}

// Historial corto, en coordenadas de mundo: la cola se queda donde paso el filo,
// no viaja pegada al personaje ni une el atacante y el objetivo con un rayo.
internal sealed class EstelaCortaEmboscada : MonoBehaviour
{
  const int Capacidad = 12;
  const float Vida = .095f;
  static readonly AnimationCurve Perfil = new AnimationCurve(
    new Keyframe(0f, .05f), new Keyframe(.72f, 1f), new Keyframe(1f, .4f));
  static readonly Color[] Tintas = { new Color(.47f, .26f, .62f), new Color(.88f, .91f, 1f) };
  readonly Vector3[] puntos = new Vector3[Capacidad];
  readonly float[] marcas = new float[Capacidad];
  readonly LineRenderer[] lineas = new LineRenderer[2];
  readonly Gradient gradiente = new Gradient();
  readonly GradientColorKey[] colores = new GradientColorKey[2];
  readonly GradientAlphaKey[] alfas = new GradientAlphaKey[3];
  int inicio, cantidad;
  float reloj, ancho, separacionMinima;

  internal static EstelaCortaEmboscada Crear()
  {
    GameObject raiz = new GameObject("Acechador_VFX_EstelaEmboscada");
    var fx = raiz.AddComponent<EstelaCortaEmboscada>();
    float cas = VfxKit.Cas;
    fx.ancho = cas * .093f;
    fx.separacionMinima = cas * .006f;
    // Sprite/Default ya esta incluido en las builds, como en LazoPurificadoraFx.
    var muestra = raiz.AddComponent<SpriteRenderer>();
    muestra.enabled = false;
    for (int i = 0; i < 2; ++i)
    {
      var capa = new GameObject(i == 0 ? "Sombra" : "Filo");
      capa.transform.SetParent(raiz.transform, false);
      var linea = capa.AddComponent<LineRenderer>();
      linea.sharedMaterial = muestra.sharedMaterial;
      linea.positionCount = 0;
      linea.useWorldSpace = true;
      linea.widthCurve = Perfil;
      linea.widthMultiplier = fx.ancho * (i == 0 ? 1f : .36f);
      linea.numCornerVertices = 2;
      linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      linea.receiveShadows = false;
      fx.lineas[i] = linea;
    }
    GulekGulVfx.AlFrente(raiz);
    fx.lineas[1].sortingOrder = fx.lineas[0].sortingOrder + 1;
    return fx;
  }

  internal void Agregar(Vector3 punto)
  {
    int cola = (inicio + cantidad - 1 + Capacidad) % Capacidad;
    if (cantidad > 0 && (punto - puntos[cola]).sqrMagnitude < separacionMinima * separacionMinima) return;
    if (cantidad == Capacidad)
    {
      inicio = (inicio + 1) % Capacidad;
      cantidad--;
    }
    int indice = (inicio + cantidad++) % Capacidad;
    puntos[indice] = punto;
    marcas[indice] = reloj;
  }

  void LateUpdate()
  {
    if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
    // Dibujar la muestra de este cuadro antes de envejecerla; a FPS bajos
    // la punta aun puede conservar una muestra anterior durante un cuadro.
    while (cantidad > 0 && reloj - marcas[inicio] > Vida)
    {
      inicio = (inicio + 1) % Capacidad;
      cantidad--;
    }
    if (cantidad == 0)
    {
      Destroy(gameObject);
      return;
    }
    int ultimo = (inicio + cantidad - 1) % Capacidad;
    float desaparicion = 1f - Mathf.Clamp01((reloj - marcas[ultimo]) / Vida);
    for (int i = 0; i < lineas.Length; ++i)
    {
      var linea = lineas[i];
      linea.positionCount = cantidad >= 2 ? cantidad : 0;
      if (cantidad < 2) continue;
      colores[0] = new GradientColorKey(Tintas[i], 0f);
      colores[1] = new GradientColorKey(Color.Lerp(Tintas[i], Color.white, i * .35f), 1f);
      float alpha = desaparicion * (i == 0 ? .48f : .96f);
      alfas[0] = new GradientAlphaKey(0f, 0f);
      alfas[1] = new GradientAlphaKey(alpha * .75f, .55f);
      alfas[2] = new GradientAlphaKey(alpha, 1f);
      gradiente.SetKeys(colores, alfas);
      linea.colorGradient = gradiente;
      for (int j = 0; j < cantidad; ++j) linea.SetPosition(j, puntos[(inicio + j) % Capacidad]);
    }
    reloj += Time.deltaTime;
  }
}

// El gesto ya está animado en el Acechador. Esta señal vive junto a la oreja
// del blanco y nunca dibuja una trayectoria desde el lanzador ni un golpe.
internal sealed class AmagueDistraerFx : MonoBehaviour
{
  static readonly Color CentroChispa=new Color(.94f,.83f,.62f);
  static readonly Color BordeChispa=new Color(.76f,.57f,.30f);
  static readonly Color Tiza=new Color(.72f,.66f,.53f);
  static readonly Color Pizarra=new Color(.51f,.49f,.45f);
  readonly SpriteRenderer[] marcas=new SpriteRenderer[4];
  Unidad blanco;
  float lado, reloj;
  bool aplicado;

  internal void Configurar(Unidad objetivo,bool exito)
  {
    blanco=objetivo; aplicado=exito;
    lado=-VfxKit.Frente(blanco);
    for(int i=0;i<(aplicado?4:3);i++)
    {
      var go=new GameObject(i<2?"Trazo alto":"Trazo bajo");
      go.transform.SetParent(transform,false);
      marcas[i]=go.AddComponent<SpriteRenderer>();
      marcas[i].sprite=VfxKit.ObtenerSpriteLinea();
      marcas[i].color=Color.clear;
    }
    GulekGulVfx.AlFrente(gameObject);
    Pintar();
  }

  void Update()
  {
    if (!blanco || !blanco.isActiveAndEnabled || blanco.HP_actual<=0f)
    { Destroy(gameObject); return; }
    if (BattleManager.Instance!=null && BattleManager.Instance.PausaCombateActiva) return;
    reloj+=Time.deltaTime;
    if (reloj >= (aplicado?.49f:.26f)) { Destroy(gameObject); return; }
    Pintar();
  }

  void Pintar()
  {
    if (!blanco) return;
    float cas=VfxKit.Cas;
    float esc=VfxKit.Esc(blanco);
    bool reducido=AccessibilitySettings.ReduceCameraSway;
    Vector3 oreja=VfxKit.Pecho(blanco,.87f)+new Vector3(.31f*esc*lado*cas,0,0);
    transform.position=oreja;
    if (!aplicado)
    {
      // Chispa breve de tres trazos dentro de la huella del amague previo.
      float t=Mathf.Clamp01(reloj/.22f);
      float pulso=Mathf.SmoothStep(0f,1f,t/.14f)*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.26f,1f,t)));
      if (AccessibilitySettings.ReduceFlashes) pulso*=.67f;
      float paso=reducido?.52f:t;
      Vector2 centro=new Vector2(lado*(.198f-.11f*paso),.082f-.049f*paso);
      Trazo(0,centro,centro+new Vector2(lado*.058f,.057f),cas,.024f,CentroChispa,pulso);
      Trazo(1,centro+new Vector2(lado*.012f,-.008f),centro+new Vector2(lado*.074f,-.017f),cas,.019f,BordeChispa,.94f*pulso);
      Trazo(2,centro+new Vector2(lado*.006f,-.021f),centro+new Vector2(lado*.03f,-.058f),cas,.016f,BordeChispa,.77f*pulso);
      return;
    }
    // Entrada tras el gesto común. Dos pliegues desplazados, no un icono fijo.
    for(int i=0;i<2;i++)
    {
      float t=(reloj-.155f-i*.036f)/.265f;
      float aplana=t<=0f || t>=1f ? 0f : Mathf.SmoothStep(0f,1f,t/.22f)*(1f-Mathf.SmoothStep(.43f,1f,t));
      float paso=reducido?.42f:Mathf.Clamp01(t);
      Vector2 a=new Vector2(lado*(.022f+.035f*paso+.066f*i),.018f-.094f*i+.03f*paso);
      Vector2 b=a+new Vector2(lado*.075f,.062f);
      Vector2 c=b+new Vector2(lado*.093f,-.034f);
      Trazo(i*2,a,b,cas,.025f,Tiza,.84f*aplana);
      Trazo(i*2+1,b,c,cas,.023f,Pizarra,.82f*aplana);
    }
  }

  void Trazo(int i,Vector2 desde,Vector2 hasta,float cas,float grosor,Color tinta,float alpha)
  {
    var sr=marcas[i];
    sr.enabled=alpha>.01f;
    if(!sr.enabled)return;
    Vector2 delta=hasta-desde;
    sr.transform.localPosition=(desde+hasta)*(.5f*cas);
    sr.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
    var bounds=sr.sprite.bounds.size;
    sr.transform.localScale=new Vector3(delta.magnitude*cas/bounds.x,grosor*cas/bounds.y,1f);
    tinta.a=alpha;
    sr.color=tinta;
  }
}
