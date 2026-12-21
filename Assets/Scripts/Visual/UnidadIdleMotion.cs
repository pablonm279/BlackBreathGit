using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UnidadIdleMotion : MonoBehaviour
{
 /* [Header("Idle Motion")]
  [SerializeField] private bool habilitado = true;
  [SerializeField] private bool soloEnBatalla = true;
  [SerializeField] private float amplitudX = 0.08f;
  [SerializeField] private float amplitudY = 3.35f;
  [SerializeField] private float amplitudRotacion = 0.06f;
  [SerializeField] private float velocidad = 0.62f;
  [SerializeField] private float suavizado = 10f;
  [SerializeField] private float factorDuranteMovimiento = 0.08f;
  [SerializeField] private float multiplicadorGlobal = 1f;
  [SerializeField] private float multiplicadorUnidadActivaJugador = 1.08f; // +8% adicional si es turno del jugador
  [SerializeField] private float amplitudReboteTurnoNuevoY = 4.2f;
  [SerializeField] private float duracionReboteTurnoNuevo = 0.36f;

  private Unidad unidad;
  private RectTransform rectImagen;
  private bool esControladaPorIA;

  private Vector2 offsetAplicado;
  private float rotacionAplicada;
  private Vector2 posicionBase;
  private float rotacionBase;
  private bool baseInicializada;
  private float faseX;
  private float faseY;
  private float faseRot;
  private float progresoReboteTurnoNuevo = -1f;

  void Awake()
  {
    unidad = GetComponent<Unidad>();
    // La presencia de IAUnidad es fija para toda la vida del objeto (no se agrega/quita en runtime),
    // asi que se cachea una vez en vez de hacer GetComponent en cada LateUpdate.
    esControladaPorIA = unidad != null && unidad.GetComponent<IAUnidad>() != null;
    VincularRect();

    faseX = Random.Range(0f, Mathf.PI * 2f);
    faseY = Random.Range(0f, Mathf.PI * 2f);
    faseRot = Random.Range(0f, Mathf.PI * 2f);
  }

  void OnEnable()
  {
    if (!VincularRect())
    {
      return;
    }

    CapturarBaseActual();
  }

  void LateUpdate()
  {
    if (!VincularRect())
    {
      return;
    }

    SincronizarBaseConCambiosExternos();

    if (!DebeAnimar())
    {
      AplicarOffset(Vector2.zero, 0f, true);
      return;
    }

    float t = Time.time * Mathf.Max(0.01f, velocidad);
    float factor = unidad != null && unidad.movimientoEnCurso ? factorDuranteMovimiento : 1f;
    float factorGlobal = Mathf.Max(0f, multiplicadorGlobal);
    if (EsUnidadActivaJugador())
    {
      factorGlobal *= Mathf.Max(0f, multiplicadorUnidadActivaJugador);
    }
    factor *= factorGlobal;

    float respiracionPrincipal = Mathf.Sin(t + faseY);
    float respiracionSecundaria = Mathf.Sin((t * 1.35f) + faseRot) * 0.06f;
    float respiracionCompuesta = (respiracionPrincipal * 0.94f) + respiracionSecundaria;
    float swayNormalizado = Mathf.Sin((t * 0.45f) + faseX);
    float sway = swayNormalizado * amplitudX * 0.22f;

    Vector2 objetivoOffset = new Vector2(
      sway,
      respiracionCompuesta * amplitudY) * factor;

    Vector2 offsetReboteTurnoNuevo = CalcularOffsetReboteTurnoNuevo();
    objetivoOffset += offsetReboteTurnoNuevo;

    float objetivoRot = (-respiracionPrincipal * 0.45f) * amplitudRotacion * factor;

    bool suavizar = suavizado > 0.01f;
    AplicarOffset(objetivoOffset, objetivoRot, suavizar);
  }

  private bool EsUnidadActivaJugador()
  {
    if (unidad == null || BattleManager.Instance == null)
    {
      return false;
    }

    if (BattleManager.Instance.unidadActiva != unidad)
    {
      return false;
    }

    // Si tiene IA, no es el turno activo de una unidad del jugador.
    return !esControladaPorIA;
  }

  void OnDisable()
  {
    if (rectImagen == null || !baseInicializada)
    {
      return;
    }

    SincronizarBaseConCambiosExternos();
    offsetAplicado = Vector2.zero;
    rotacionAplicada = 0f;

    rectImagen.anchoredPosition = posicionBase;
    Vector3 e = rectImagen.localEulerAngles;
    e.z = rotacionBase;
    rectImagen.localEulerAngles = e;
  }

  private bool VincularRect()
  {
    if (unidad == null)
    {
      unidad = GetComponent<Unidad>();
      if (unidad == null)
      {
        return false;
      }

      esControladaPorIA = unidad.GetComponent<IAUnidad>() != null;
    }

    if (rectImagen == null)
    {
      Image img = unidad.uImage;
      if (img == null)
      {
        return false;
      }

      rectImagen = img.rectTransform;
      baseInicializada = false;
    }

    return rectImagen != null;
  }

  private void CapturarBaseActual()
  {
    if (rectImagen == null)
    {
      return;
    }

    posicionBase = rectImagen.anchoredPosition;
    rotacionBase = ObtenerRotacionActual();
    offsetAplicado = Vector2.zero;
    rotacionAplicada = 0f;
    baseInicializada = true;
  }

  private void SincronizarBaseConCambiosExternos()
  {
    if (rectImagen == null)
    {
      return;
    }

    if (!baseInicializada)
    {
      CapturarBaseActual();
      return;
    }

    Vector2 posicionEsperada = posicionBase + offsetAplicado;
    Vector2 deltaPosicion = rectImagen.anchoredPosition - posicionEsperada;
    if (deltaPosicion.sqrMagnitude > 0.0001f)
    {
      posicionBase += deltaPosicion;
    }

    float rotacionEsperada = rotacionBase + rotacionAplicada;
    float deltaRotacion = Mathf.DeltaAngle(rotacionEsperada, ObtenerRotacionActual());
    if (Mathf.Abs(deltaRotacion) > 0.001f)
    {
      rotacionBase += deltaRotacion;
    }
  }

  private bool DebeAnimar()
  {
    if (!habilitado || rectImagen == null)
    {
      return false;
    }

    if (soloEnBatalla && BattleManager.Instance == null)
    {
      return false;
    }

    if (unidad == null)
    {
      return false;
    }

    if (!unidad.gameObject.activeInHierarchy || unidad.HP_actual <= 0f)
    {
      return false;
    }

    // Excluir unidades que no deben tener respiracion visual.
    if (unidad.esInmobil || unidad.esEtereo || unidad.estado_congelado > 0 || unidad.estado_aturdido > 0)
    {
      return false;
    }

    // No aplicar a voladoras (esten o no volando en este instante).
    if (unidad.unidadVoladora || unidad.estado_Volando)
    {
      return false;
    }

    return true;
  }

  public void ReproducirReboteTurnoNuevo()
  {
    if (!VincularRect())
    {
      return;
    }

    SincronizarBaseConCambiosExternos();
    progresoReboteTurnoNuevo = 0f;
  }

  private void AplicarOffset(Vector2 objetivoOffset, float objetivoRot, bool suavizarMovimiento)
  {
    if (!baseInicializada)
    {
      CapturarBaseActual();
    }

    if (suavizarMovimiento)
    {
      float lerp = Mathf.Clamp01(Time.deltaTime * suavizado);
      offsetAplicado = Vector2.Lerp(offsetAplicado, objetivoOffset, lerp);
      rotacionAplicada = Mathf.Lerp(rotacionAplicada, objetivoRot, lerp);
    }
    else
    {
      offsetAplicado = objetivoOffset;
      rotacionAplicada = objetivoRot;
    }

    rectImagen.anchoredPosition = posicionBase + offsetAplicado;
    Vector3 e = rectImagen.localEulerAngles;
    e.z = rotacionBase + rotacionAplicada;
    rectImagen.localEulerAngles = e;
  }

  private float ObtenerRotacionActual()
  {
    return Mathf.DeltaAngle(0f, rectImagen.localEulerAngles.z);
  }

  private Vector2 CalcularOffsetReboteTurnoNuevo()
  {
    if (progresoReboteTurnoNuevo < 0f)
    {
      return Vector2.zero;
    }

    float duracion = Mathf.Max(0.01f, duracionReboteTurnoNuevo);
    progresoReboteTurnoNuevo += Time.deltaTime / duracion;
    float progresoClamped = Mathf.Clamp01(progresoReboteTurnoNuevo);
    float desplazamientoY = Mathf.Sin(progresoClamped * Mathf.PI) * amplitudReboteTurnoNuevoY;

    if (progresoReboteTurnoNuevo >= 1f)
    {
      progresoReboteTurnoNuevo = -1f;
    }

    return Vector2.up * desplazamientoY;
  }*/
}

[DefaultExecutionOrder(500)]
[DisallowMultipleComponent]
public sealed class UnidadStatusVfxController : MonoBehaviour
{
  private Unidad unidad;
  private Image imagen;
  private UnidadAnimacionIlustrada motor;
  private TintaEstados grafico;
  private LlamaEstado llama;
  private Image tinte;
  private EspejoMallaUnidad espejo;
  private EscudoCanalizadorGrafico escudoCanalizador;
  private float visibilidadEscudo;

  private void Awake()
  {
    unidad = GetComponent<Unidad>();
  }

  private bool EsEscudoEnergeticoCanalizadorActivo()
  {
    return unidad is ClaseCanalizador && (unidad.TieneBuffNombre("Escudo Energ\u00e9tico")
      || GetComponent<ReaccionEscudoEnergetico>() != null);
  }

  private void LateUpdate()
  {
    if (!unidad || !unidad.uImage || !unidad.uImage.isActiveAndEnabled || unidad.HP_actual <= 0f
      || unidad.EstaOcultoVisualmenteParaJugador())
    {
      Ocultar();
      return;
    }

    bool especial = EsEscudoEnergeticoCanalizadorActivo();
    if (!grafico && !especial && !TintaEstados.HayEstado(unidad)) return;
    if (imagen != unidad.uImage || !grafico)
    {
      Desvincular();
      imagen = unidad.uImage;
      motor = imagen.GetComponent<UnidadAnimacionIlustrada>();
      grafico = Capa<TintaEstados>("StatusVfx_Tinta");
      // Desfasar las unidades sin consumir el generador aleatorio de combate.
      grafico.reloj = (GetInstanceID() & 1023) * .03125f;
    }
    if (!motor && (grafico.enabled || especial || TintaEstados.HayEstado(unidad))) imagen.TryGetComponent(out motor);
    float dt = BattleManager.Instance && BattleManager.Instance.PausaCombateActiva ? 0f : Time.deltaTime;
    float alpha = unidad.ObtenerMultiplicadorAlphaVisual();
    grafico.Actualizar(unidad, motor, especial, alpha, dt);
    if (grafico.fuego > 0)
    {
      if (!llama) llama = Capa<LlamaEstado>("StatusVfx_Llama");
      llama.enabled = true;
      llama.Animar(grafico);
    }
    else if (llama) llama.enabled = false;

    // El tinte va detrás de las trazas y copia solo la ilustración. Nunca escribe el color base.
    float hielo = grafico.hielo, condena = grafico.condena;
    if (unidad.bGrande && unidad.TryGetComponent(out LamentosAspecto2D arbol) && arbol.Visible)
    {
      // La pátina del jefe se aplica a su corteza, nunca al atlas oculto.
      arbol.Patina(hielo, condena);
      if (tinte) tinte.enabled = false;
    }
    else if (hielo > 0 || condena > 0)
    {
      if (!tinte)
      {
        tinte = Capa<Image>("StatusVfx_Patina");
        espejo = tinte.gameObject.AddComponent<EspejoMallaUnidad>();
        tinte.transform.SetSiblingIndex(grafico.transform.GetSiblingIndex());
      }
      tinte.enabled = true;
      tinte.sprite = imagen.overrideSprite;
      tinte.type = imagen.type;
      tinte.preserveAspect = imagen.preserveAspect;
      tinte.rectTransform.pivot = imagen.rectTransform.pivot;
      espejo.fuente = motor;
      Color tono = Color.Lerp(new Color(.51f,.29f,.38f), new Color(.51f,.73f,.81f), hielo / (hielo + condena));
      tono.a = alpha * Mathf.Min(.58f, hielo * .51f + condena * .32f);
      tinte.color = tono;
      tinte.SetVerticesDirty();
    }
    else if (tinte) tinte.enabled = false;

    // Conservar la silueta y el apoyo propios del Canalizador también durante la salida.
    if (especial || visibilidadEscudo > 0)
    {
      if (!escudoCanalizador)
      {
        escudoCanalizador = Capa<EscudoCanalizadorGrafico>("EscudoEnergetico");
        var rt = escudoCanalizador.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(.5f,.5f);
        rt.pivot = new Vector2(.5f,.5f);
      }
      visibilidadEscudo = Mathf.MoveTowards(visibilidadEscudo, especial ? 1 : 0, dt * (especial ? 5f : 6.2f));
      escudoCanalizador.enabled = visibilidadEscudo > 0;
      float apoyoX = motor != null && motor.canalizador != null ? motor.canalizador.ApoyoX : .5f;
      Vector2 tamano = imagen.rectTransform.rect.size;
      escudoCanalizador.rectTransform.anchoredPosition = Vector2.Scale(tamano, new Vector2(apoyoX - .72f,.01f));
      escudoCanalizador.rectTransform.sizeDelta = Vector2.Scale(tamano, new Vector2(.36f,.68f));
      if (unidad.estado_congelado > 0 || unidad.estado_aturdido > 0) dt = 0;
      escudoCanalizador.Animar(dt, visibilidadEscudo, unidad.barreraDeDanio, alpha);
    }
  }

  private T Capa<T>(string nombre) where T : MaskableGraphic
  {
    var go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
    var rt = (RectTransform)go.transform;
    rt.SetParent(imagen.transform, false);
    rt.anchorMin = Vector2.zero;
    rt.anchorMax = Vector2.one;
    rt.offsetMin = rt.offsetMax = Vector2.zero;
    T capa = go.AddComponent<T>();
    capa.raycastTarget = false;
    capa.maskable = false;
    return capa;
  }

  private void Ocultar()
  {
    if (grafico && grafico.enabled) grafico.Limpiar();
    if (tinte) tinte.enabled = false;
    if (llama) llama.enabled = false;
    if (escudoCanalizador) escudoCanalizador.enabled = false;
    visibilidadEscudo = 0;
  }

  private void OnDisable() => Ocultar();
  private void OnDestroy() => Desvincular();

  private void Desvincular()
  {
    Ocultar();
    if (grafico) Destroy(grafico.gameObject);
    if (llama) Destroy(llama.gameObject);
    if (tinte) Destroy(tinte.gameObject);
    if (escudoCanalizador) Destroy(escudoCanalizador.gameObject);
    grafico = null;
    llama = null;
    tinte = null;
    espejo = null;
    escudoCanalizador = null;
  }
}

// La llama vertical original comparte el anclaje del impacto. La raíz se mantiene
// sobre el cuerpo y los pliegues se propagan hacia la punta.
internal sealed class LlamaEstado : MaskableGraphic
{
  private static Texture2D textura;
  private TintaEstados estado;
  public override Texture mainTexture => textura;

  internal void Animar(TintaEstados actual)
  {
    if (!textura && !estado)
    {
      textura = Resources.Load<Texture2D>("VFX/llamadivina 1");
      SetMaterialDirty();
    }
    estado = actual;
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    if (!estado || !textura || estado.fuego <= 0) return;
    float t = estado.TiempoLlama;
    float a = estado.fuego * estado.opacidad;
    // Dos lenguas laterales más cortas y una central, con ritmos distintos.
    for (int j=0; j<3; ++j)
    {
      int lado = j==0 ? -1 : j==1 ? 1 : 0;
      float fase = t*(5.6f+.75f*j)+j*2.4f;
      float h = (lado==0 ? .46f : .31f) * (.84f+.16f*estado.fuego)
        * (1f+.085f*Mathf.Sin(fase)+.054f*Mathf.Sin(fase*1.7f));
      float ancho = lado==0 ? .174f : .125f;
      Vector2 baseLlama = estado.entrada + Vector2.Scale(estado.escala,
        new Vector2(.075f*lado,-.125f+.019f*lado));
      const int pasos = 16;
      for (int i=0; i<=pasos; ++i)
      {
        float f = i/(float)pasos;
        float pliegue = Mathf.Sin(fase-7f*f)+.5f*Mathf.Sin(fase*1.74f-11f*f);
        float x = f*(.027f*pliegue+.03f*lado);
        float w = ancho*(1f+.09f*pliegue);
        Color color = Color.Lerp(new Color(.98f,.55f,.19f),new Color(.77f,.21f,.065f),f);
        color.a = a * (lado==0 ? .94f : .71f) * Mathf.SmoothStep(0,1,f*7f) * (1f-f*f*.67f);
        int n = vh.currentVertCount;
        for (int k=0; k<2; ++k)
        {
          Vector2 p = baseLlama + Vector2.Scale(estado.escala,new Vector2(x+(2*k-1)*w,h*f));
          vh.AddVert(p,color,new Vector2(lado==1 ? 1-k : k, f));
        }
        if (i==0) continue;
        vh.AddTriangle(n-2,n,n+1);
        vh.AddTriangle(n-2,n+1,n-1);
      }

      // La misma veta de la textura dibuja el centro más caliente. Se afila
      // mientras asciende y cambia de dirección con el resto de la llama.
      for (int i=0; i<=pasos; i++)
      {
        float f = i/(float)pasos;
        float y = .13f+.65f*f;
        float x = y*(.027f*(Mathf.Sin(fase-7f*y)+.5f*Mathf.Sin(fase*1.74f-11f*y))+.03f*lado)
          + .009f*Mathf.Sin(fase*1.21f-f*8);
        float w = ancho*.216f*(1-f*f)*Mathf.SmoothStep(0,1,4*f);
        Color centro = Color.Lerp(new Color(1f,.71f,.28f),new Color(1f,.31f,.075f),f);
        centro.a = a*(lado==0 ? .97f : .8f)*(1f-f*f*.38f);
        Color borde = new Color(.86f,.21f,.04f,.09f*a);
        int n = vh.currentVertCount;
        for (int k=-1; k<=1; ++k)
        {
          Vector2 p = baseLlama + Vector2.Scale(estado.escala,new Vector2(x+k*w,h*y));
          vh.AddVert(p,k==0 ? centro : borde,new Vector2(.5f+.07f*k,.102f+.14f*f));
        }
        if (i>0) TintaEstados.UnirFila(vh,n,3);
      }
    }
  }
}

// Coordenadas desde el apoyo, en alturas de cuerpo.
// La mezcla normal conserva negros incluso en nieve y evita iluminar el fondo.
internal sealed class TintaEstados : MaskableGraphic
{
  internal float reloj, hielo, condena, fuego, opacidad;
  internal Vector2 entrada, escala;
  internal float TiempoLlama => reloj * (reducido ? .52f : 1f);
  private float veneno, acido, sangre, barrera, aturdido, inmovil, silencio;
  private float carga, absorcion, barreraAnterior, urgencia;
  private Vector2 pies;
  private bool reducido, sinSuelo;
  private int detalle;
  private static Texture2D atlas;

  internal static bool HayEstado(Unidad u) =>
    u.estado_ardiendo > 0 || u.estado_congelado > 0 || u.estado_sangrado > 0 || u.estado_veneno > 0
    || u.estado_acido > 0 || u.estado_aturdido > 0 || u.estado_Condenado > 0 || u.estado_inmovil > 0
    || u.estado_silenciado > 0 || u.barreraDeDanio > .01f;

  internal void Limpiar()
  {
    hielo = condena = fuego = veneno = acido = sangre = barrera = aturdido = inmovil = silencio = 0;
    absorcion = barreraAnterior = 0;
    enabled = false;
  }

  internal void Actualizar(Unidad u, UnidadAnimacionIlustrada motor, bool especial, float alpha, float dt)
  {
    if (!enabled && !HayEstado(u)) return;
    reducido = AccessibilitySettings.ReduceFlashes;
    detalle = (int)GraphicsQuality.GetParticles();
    reloj += dt;
    // Un solo stack ya tiene silueta. Los siguientes acentúan el material sin multiplicar emisores.
    float Paso(float actual, int n) => Mathf.MoveTowards(actual,
      n > 0 ? .82f + .06f * Mathf.Min(n - 1, 3) : 0f, dt * (n > 0 ? 4.8f : 6f));
    fuego = Paso(fuego, u.estado_ardiendo);
    hielo = Paso(hielo, u.estado_congelado);
    veneno = Paso(veneno, u.estado_veneno);
    acido = Paso(acido, u.estado_acido);
    sangre = Paso(sangre, u.estado_sangrado);
    aturdido = Paso(aturdido, u.estado_aturdido);
    silencio = Paso(silencio, u.estado_silenciado);
    inmovil = Paso(inmovil, u.estado_inmovil);
    condena = Paso(condena, u.estado_Condenado);
    if (condena > 0 && u.estado_Condenado > 0)
      urgencia = Mathf.Clamp01(.1f * u.estado_CondenadoTurnosSeguidos + .12f * (3 - u.estado_Condenado));

    bool hayBarrera = !especial && u.barreraDeDanio > .01f;
    barrera = Paso(barrera, hayBarrera ? 4 : 0);
    // Opacidad según los puntos restantes. Con 1 punto queda el 9,5 % del brillo máximo.
    if (hayBarrera) carga = 1f - Mathf.Exp(-u.barreraDeDanio / 10f);
    absorcion = !reducido && barreraAnterior > u.barreraDeDanio ? 1f : Mathf.Max(0, absorcion - 4f * dt);
    barreraAnterior = hayBarrera ? u.barreraDeDanio : 0;
    float densidad = fuego + hielo + veneno + sangre + acido + inmovil + condena;
    enabled = densidad + barrera + aturdido + silencio > 0;
    if (!enabled) return;
    opacidad = alpha * Mathf.Lerp(1f,.76f,Mathf.InverseLerp(1f,4f,densidad));
    sinSuelo = u.unidadVoladora || u.estado_Volando;

    Rect r = rectTransform.rect;
    float alto = r.height * .89f;
    pies = new Vector2(r.center.x, r.yMin + r.height * .025f);
    if (motor && motor.npc != null)
    {
      pies = rectTransform.InverseTransformPoint(motor.npc.PuntoIlustrado(0f));
      alto = rectTransform.InverseTransformPoint(motor.npc.PuntoIlustrado(1f)).y - pies.y;
    }
    else if (motor && motor.PerfilActivo != null)
    {
      var perfil = motor.PerfilActivo;
      float x = motor.canalizador != null ? motor.canalizador.ApoyoX : perfil.apoyo.x + perfil.desplazamientoHorizontal;
      pies = Rect.NormalizedToPoint(r, new Vector2(x, perfil.apoyo.y + .015f));
    }
    Vector3 s = rectTransform.lossyScale;
    escala = new Vector2(alto * Mathf.Abs(s.y) / Mathf.Max(.00001f,Mathf.Abs(s.x)), alto);
    if (fuego > 0)
    {
      entrada = u.puntoEntrante ? (Vector2)rectTransform.InverseTransformPoint(u.puntoEntrante.position)
        : pies + Vector2.up*(alto*.5f);
    }
    SetVerticesDirty();
  }

  // Una mancha de humo compartida y una esquina opaca para cortes a tinta.
  public override Texture mainTexture
  {
    get
    {
      if (atlas) return atlas;
      const int lado = 128;
      atlas = new Texture2D(lado, lado, TextureFormat.RGBA32, false)
        { name = "HollinEstados", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
      var pixeles = new Color32[lado * lado];
      for (int y=0; y<lado; ++y)
      for (int x=0; x<lado; ++x)
      {
        float u = (x-64)/58f, v = (y-64)/58f;
        float ruido = .65f * Mathf.PerlinNoise(x*.055f,y*.055f) + .35f * Mathf.PerlinNoise(x*.18f,y*.18f);
        float a = Mathf.Clamp01((1f-u*u-v*v) * (ruido*2.4f-.47f));
        pixeles[x+y*lado] = new Color(1,1,1,x<4 && y<4 ? 1f : a*a);
      }
      atlas.SetPixels32(pixeles);
      atlas.Apply(false,true);
      return atlas;
    }
  }

  private static Color Tono(int rgb, float a = 1f) =>
    new Color((rgb >> 16)/255f, ((rgb >> 8) & 255)/255f, (rgb & 255)/255f, a);

  private void Punto(VertexHelper vh, Vector2 p, Color c, Vector2 uv = default)
  {
    c.a *= opacidad;
    vh.AddVert(pies + Vector2.Scale(p,escala), c, uv);
  }

  private void Faceta(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color baseA, Color baseB, Color punta)
  {
    int i = vh.currentVertCount;
    Punto(vh,a,baseA);
    Punto(vh,b,baseB);
    Punto(vh,c,punta);
    vh.AddTriangle(i,i+1,i+2);
  }

  private void Trazo(VertexHelper vh, Vector2 a, Vector2 b, float ancho, Color sombra, Color filo)
  {
    Vector2 eje = b-a;
    float largo = eje.magnitude;
    if (largo < .0001f) return;
    Vector2 n = new Vector2(-eje.y,eje.x) * (ancho/largo);
    Vector2 centro = a + eje*.44f;
    int i = vh.currentVertCount;
    Punto(vh,a,sombra);
    Punto(vh,centro+n,filo);
    Punto(vh,b,filo);
    Punto(vh,centro-n,sombra);
    vh.AddTriangle(i,i+1,i+2);
    vh.AddTriangle(i,i+2,i+3);
  }

  private void Humo(VertexHelper vh, Vector2 p, float ancho, float alto, float giro, Color c)
  {
    Vector2 d = new Vector2(Mathf.Cos(giro), Mathf.Sin(giro));
    Vector2 n = new Vector2(-d.y,d.x)*alto;
    d *= ancho;
    int i = vh.currentVertCount;
    Punto(vh,p-d-n,c,new Vector2(.04f,.04f));
    Punto(vh,p-d+n,c,new Vector2(.04f,.96f));
    Punto(vh,p+d+n,c,new Vector2(.96f,.96f));
    Punto(vh,p+d-n,c,new Vector2(.96f,.04f));
    vh.AddTriangle(i,i+1,i+2);
    vh.AddTriangle(i,i+2,i+3);
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    if (escala.y <= 0 || opacidad <= 0) return;
    if (veneno > 0) Vaho(vh);
    if (fuego > 0) Brasas(vh);
    if (hielo > 0) Escarcha(vh);
    if (inmovil > 0) CruzInmovil(vh);
    if (acido > 0) Goteo(vh,true);
    if (sangre > 0)
    {
      // Comprimir solo el eje horizontal del sangrado, incluidas las manchas rotadas.
      float anchoOriginal = escala.x;
      escala.x *= .78f;
      Goteo(vh,false);
      escala.x = anchoOriginal;
    }
    if (condena > 0) Sello(vh);
    if (aturdido > 0) AureolaAturdido(vh);
    if (silencio > 0)
    {
      // Dos trazos de tinta apagados, unidos por un corte cobrizo: sin fogonazos.
      var centro = pies + new Vector2(0, escala.y * .77f);
      var oscuro = new Color(.22f, .14f, .29f, .78f * silencio * opacidad);
      var cobre = new Color(.70f, .43f, .33f, .82f * silencio * opacidad);
      Trazo(vh, centro - new Vector2(escala.x * .09f, 0), centro + new Vector2(escala.x * .09f, 0), escala.y * .021f, oscuro, oscuro);
      Trazo(vh, centro + new Vector2(-escala.x * .04f, -escala.y * .025f), centro + new Vector2(escala.x * .04f, escala.y * .025f), escala.y * .012f, oscuro, cobre);
    }
    if (barrera > 0) Defensa(vh);
  }

  private void Brasas(VertexHelper vh)
  {
    if (escala.x <= 0) return;
    Vector2 centro = new Vector2((entrada.x-pies.x)/escala.x,(entrada.y-pies.y)/escala.y);
    float t = TiempoLlama;
    Humo(vh,centro,.19f,.17f,t*.37f,Tono(0x9b3615,.54f*fuego));
    for (int i=0; i<4+detalle; i++)
    {
      float f = Mathf.Repeat(t*.81f+i*.382f,1f);
      float x = .083f*Mathf.Sin(i*4.5f)+.038f*Mathf.Sin(t*4f+i*2f);
      Vector2 p = centro + new Vector2(x,.025f+.31f*f);
      float a = fuego*Mathf.Sin(f*Mathf.PI);
      Humo(vh,p,.089f,.106f,t*.42f+i,Tono(0x251714,.35f*a));
      Trazo(vh,p,p+new Vector2(.006f,.023f),.006f,Tono(0x963214,a),Tono(0xea9747,a));
    }
  }

  private void Escarcha(VertexHelper vh)
  {
    // Caras opacas en la base y fisuras claras solo en una arista.
    for (int i=0; i<11; i++)
    {
      float x = (i-5)*.05f+.012f*Mathf.Sin(i*5f);
      float h = (.046f+.15f*Mathf.Repeat(i*.73f,1)+.44f*Mathf.Abs(x))*hielo;
      if (i==1 || i==8) h *= 1.48f;
      if (i==4 || i==6) h *= .52f;
      Vector2 baseHielo = new Vector2(x,-.005f+.009f*(i%3));
      Humo(vh,baseHielo+Vector2.up*.037f,.118f,.074f,i,Tono(0x344957,.74f*hielo));
      Vector2 punta = baseHielo + new Vector2(x*.31f+.056f*Mathf.Sin(i*5),h);
      Vector2 a = baseHielo + new Vector2(-.051f,h*.23f);
      Vector2 b = baseHielo + new Vector2(.043f,h*.42f);
      Vector2 c = baseHielo + new Vector2(-.008f,h*.6f);
      Color fondo = Tono(0x182833,.86f*hielo), plano = Tono(0x527383,.84f*hielo);
      Color canto = Tono(0xb2c8c7,.92f*hielo);
      Faceta(vh,a,punta,c,plano,canto,plano);
      Faceta(vh,c,punta,b,fondo,plano,fondo);
      Faceta(vh,a,baseHielo,c,plano,fondo,fondo);
      Faceta(vh,c,baseHielo,b,plano,fondo,plano);
      Trazo(vh,a,punta,.0055f,plano,canto);
      Trazo(vh,a,c,.003f,canto,plano);
      Trazo(vh,baseHielo-Vector2.right*.048f,baseHielo+Vector2.right*.071f,.012f,fondo,plano);
    }
    for (int i=0; i<6+detalle; i++)
    {
      float f = Mathf.Repeat(reloj*.32f+i*.618f,1);
      Vector2 p = new Vector2(.22f*Mathf.Sin(i*4.2f)+.02f*f,.47f-.32f*f);
      Trazo(vh,p,p+new Vector2(.012f,.036f),.007f,Tono(0x485e69,hielo),Tono(0xb7ced1,hielo*Mathf.Sin(f*3.14f)));
    }
  }

  private void Vaho(VertexHelper vh)
  {
    // Vapor alrededor del torso, por debajo del rostro.
    for (int i=0; i<10+detalle*3; i++)
    {
      float lado = i%2==0 ? -1 : 1;
      float f = Mathf.Repeat(reloj*(.32f+.027f*(i%3))+i*.382f,1);
      float a = veneno*Mathf.Sin(f*Mathf.PI);
      float x = lado*(.122f+.067f*Mathf.Sin(5f*f+i)+.042f*f);
      Vector2 p = new Vector2(x,.34f+.34f*f+.03f*Mathf.Sin(i*2f));
      float giro = lado*(f*2.4f+i);
      Humo(vh,p,.165f,.097f+f*.077f,giro,Tono(0x1a2819,.72f*a));
      Humo(vh,p+new Vector2(.02f*lado,.022f),.108f,.053f+f*.032f,giro,Tono(0x849748,.69f*a));
      if (i%3!=0) continue;
      Vector2 anterior = p;
      for (int j=1; j<=12; j++)
      {
        float u = j/12f;
        Vector2 actual = p+new Vector2(lado*.046f*Mathf.Sin(6*u+giro)*u,u*.11f);
        Color c = Tono(0xa2ae67,.52f*a*Mathf.Sin(u*Mathf.PI));
        Trazo(vh,anterior,actual,.007f,c,c);
        anterior = actual;
      }
    }
  }

  internal const float EscalaSangrado = .9f;
  internal const float DesplazamientoSangrado = .045f;

  private void Goteo(VertexHelper vh, bool corrosivo)
  {
    float a = corrosivo ? acido : sangre;
    float tam = corrosivo ? 1f : EscalaSangrado;
    // Desplazar en pantalla aunque la imagen esté invertida. Mantener el centro
    // de la herida a la misma altura y el final de la caída en el suelo.
    float dx = corrosivo ? 0f : DesplazamientoSangrado * Mathf.Sign(rectTransform.TransformVector(Vector3.right).x);
    Color borde = Tono(corrosivo ? 0x382710 : 0x240105,a);
    Color cuerpo = Tono(corrosivo ? 0xb79930 : 0x850509,a);
    Color reflejo = Tono(corrosivo ? 0xcfba64 : 0xb91416,a);
    int regueros = corrosivo ? 4 : 3;
    for (int i=0; i<regueros; i++)
    {
      float lado = corrosivo ? 1 : -1;
      float x = lado*(.037f+i*.042f+.014f*Mathf.Sin(i*4f));
      float y = .48f+.115f*Mathf.Sin(i*4.1f)+(corrosivo ? .12f : 0);
      if (!corrosivo)
      {
        x = -.10f + (x+.10f)*tam + dx;
        y = .48f + (y-.48f)*tam;
      }
      float f = Mathf.Repeat(reloj*(corrosivo ? .54f : .76f)+.257f*i,1);
      Vector2 origen = new Vector2(x,y);
      if (corrosivo)
      {
        Humo(vh,origen,.101f,.082f,i,Tono(0x38280c,.9f*a));
        for (int j=0; j<3; j++)
        {
          Vector2 picadura = origen + new Vector2(.033f*Mathf.Sin(j*2+i),.039f*Mathf.Cos(j*3+i));
          Humo(vh,picadura,.027f,.022f,j,borde);
          Trazo(vh,picadura,picadura+new Vector2(.008f,-.026f),.009f,cuerpo,reflejo);
        }
        Humo(vh,origen+new Vector2(.026f*f,.16f*f),.053f,.085f,f+i,Tono(0xc4af64,.56f*a*Mathf.Sin(f*3.14f)));
      }
      else
      {
        Humo(vh,origen,.082f*tam,.051f*tam,i,Tono(0x500207,.81f*a));
        Vector2 corte = new Vector2(.037f+.014f*Mathf.Cos(i),.024f*Mathf.Sin(i+1f))*tam;
        Trazo(vh,origen-corte,origen+corte,.017f*tam,borde,cuerpo);
      }
      // Primero se adhiere, se estira y luego se desprende con aceleración.
      float largo = tam*(.064f+.037f*(i%3))*(.72f+.28f*Mathf.Clamp01(f*4));
      Vector2 raiz = origen+new Vector2(.006f*lado*tam,-largo);
      Trazo(vh,origen+Vector2.up*(.02f*tam),raiz,corrosivo ? .021f : .016f*tam,borde,cuerpo);
      Trazo(vh,origen,raiz,.006f*tam,cuerpo,reflejo);
      float caida = Mathf.Clamp01((f-.35f)/.43f);
      Vector2 p = raiz + new Vector2(lado*caida*.018f*tam,-(raiz.y-.016f*tam)*caida*caida);
      if (f<.78f)
      {
        float r = .017f*tam*Mathf.Clamp01(f*5);
        Vector2 cola = p+Vector2.up*(r*(1.55f+3f*caida));
        Vector2 bajo = p-Vector2.up*r;
        Trazo(vh,cola,bajo,r*.71f,borde,cuerpo);
        Humo(vh,p,r*1.9f,r*2.2f,i,cuerpo);
        Trazo(vh,p+Vector2.up*r,bajo,r*.7f,cuerpo,reflejo);
      }
      if (sinSuelo) continue;
      float impacto = Mathf.Clamp01((f-.78f)/.22f);
      Vector2 suelo = new Vector2(x+.024f*lado*tam,.008f*(i%2)*tam);
      Humo(vh,suelo,.101f*tam,.026f*tam,.13f*i,borde);
      Trazo(vh,suelo-Vector2.right*(.067f*tam),suelo+Vector2.right*(.061f*tam),.009f*tam,borde,cuerpo);
      if (impacto>0)
      {
        Vector2 salto = new Vector2(.057f*lado*impacto,.14f*impacto*(1-impacto))*tam;
        Trazo(vh,suelo+salto,suelo+salto*1.45f,.009f*tam*(1-impacto),cuerpo,reflejo);
      }
    }
  }

  private void CruzInmovil(VertexHelper vh)
  {
    // Aspa en perspectiva, bajo las botas. El halo cae a cero a ambos lados.
    float a = inmovil * (reducido ? .7f : .7f+.05f*Mathf.Sin(reloj*2.2f));
    Vector2 centro = new Vector2(0,-.023f);
    for (int lado=-1; lado<=1; lado+=2)
    {
      Vector2 eje = new Vector2(.229f,.064f*lado);
      Vector2 n = new Vector2(-eje.y,eje.x).normalized;
      for (int i=0; i<=12; i++)
      {
        float f = i/6f-1f;
        Vector2 p = centro + eje*f;
        float fuerza = a*Mathf.Clamp01((1-Mathf.Abs(f))*2.6f);
        int k = vh.currentVertCount;
        Punto(vh,p-n*.046f,Tono(0x821114,0));
        Punto(vh,p-n*.014f,Tono(0x961117,.32f*fuerza));
        Punto(vh,p-n*.008f,Tono(0x751114,.86f*fuerza));
        Punto(vh,p,Tono(0xdf3d2b,fuerza));
        Punto(vh,p+n*.008f,Tono(0x971416,.87f*fuerza));
        Punto(vh,p+n*.014f,Tono(0xb12219,.32f*fuerza));
        Punto(vh,p+n*.046f,Tono(0x821114,0));
        if (i>0) UnirFila(vh,k,7);
      }
    }
  }

  private void Sello(VertexHelper vh)
  {
    float t = reducido ? 0 : reloj*(2f+urgencia*1.5f);
    float pulso = .5f+.5f*Mathf.Sin(t);
    float a = condena*(.82f+.18f*pulso);
    Color negro = Tono(0x1a0e17,a), vino = Tono(0x873447,a), hueso = Tono(0xc59283,a);
    Vector2 centro = new Vector2(0,.57f);
    Humo(vh,centro,.255f,.24f,0,negro);
    for (int i=0; i<12; i++)
    {
      float ang = i*Mathf.PI/6;
      Vector2 d = new Vector2(Mathf.Cos(ang),Mathf.Sin(ang));
      Vector2 n = new Vector2(-d.y,d.x);
      Vector2 p = centro+d*(.124f-.012f*pulso);
      Trazo(vh,p-n*.051f,p+n*.052f,.018f,negro,vino);
      Trazo(vh,p,p+d*(.026f+.026f*(i%3)+.036f*urgencia),.012f,vino,hueso);
    }
    for (int lado=-1; lado<=1; lado+=2)
    {
      Vector2 nodo = centro+new Vector2(.045f*lado,0);
      Trazo(vh,centro+Vector2.up*.1f,nodo,.016f,vino,hueso);
      Trazo(vh,nodo,centro-Vector2.up*.137f,.014f,hueso,vino);
    }
    Trazo(vh,centro+Vector2.up*.039f,centro-Vector2.up*.064f,.012f,negro,hueso);
  }

  private void AureolaAturdido(VertexHelper vh)
  {
    const int segmentos = 40;
    const float radioX = .098f, radioY = .019f;
    float fase = reloj * (reducido ? 1.4f : 3.2f);
    float movimiento = reducido ? .25f : 1f;
    Vector2 centro = new Vector2(.012f * Mathf.Sin(fase), .005f * Mathf.Cos(fase)) * movimiento;
    centro.y += 1.04f;
    float giro = .095f * movimiento * Mathf.Sin(fase + .8f);
    Vector2 eje = new Vector2(Mathf.Cos(giro), Mathf.Sin(giro));
    Vector2 vertical = new Vector2(-eje.y, eje.x);
    Color borde = Tono(0x583600, aturdido);
    Color amarillo = Tono(0xffdf19, aturdido);
    for (int i = 0; i <= segmentos; ++i)
    {
      float angulo = i * (2f * Mathf.PI / segmentos);
      float x = Mathf.Cos(angulo), y = Mathf.Sin(angulo);
      Vector2 p = centro + eje * (radioX * x) + vertical * (radioY * y);
      // La normal de la elipse mantiene el grosor también en los extremos.
      Vector2 normal = (eje * (radioY * x) + vertical * (radioX * y)).normalized;
      int inicio = vh.currentVertCount;
      Punto(vh, p + normal * .009f, borde);
      Punto(vh, p + normal * .005f, amarillo);
      Punto(vh, p - normal * .005f, amarillo);
      Punto(vh, p - normal * .009f, borde);
      if (i > 0) UnirFila(vh, inicio, 4);
    }
  }

  internal static void UnirFila(VertexHelper vh, int inicio, int columnas)
  {
    for (int j=inicio; j<inicio+columnas-1; ++j)
    {
      vh.AddTriangle(j-columnas,j,j+1);
      vh.AddTriangle(j-columnas,j+1,j+1-columnas);
    }
  }

  private void Defensa(VertexHelper vh)
  {
    // Membrana fina. Un reflejo recorre el filo y se disipa en los extremos.
    float fase = reloj*1.62f;
    for (int lado=-1; lado<=1; lado+=2)
    {
      float onda = reducido ? 0f : Mathf.Sin(fase+.46f*lado);
      const int pasos = 40;
      for (int i=0; i<=pasos; i++)
      {
        float y = i/(float)pasos-.5f;
        float curva = 1-4*y*y;
        float golpe = absorcion*Mathf.Clamp01(1-6*Mathf.Abs(Mathf.Abs(y)-.38f*(1-absorcion)));
        float reflejo = reducido ? 0f : Mathf.Max(0,1f-5f*Mathf.Abs(y-onda*.39f));
        float a = barrera*carga*Mathf.SmoothStep(0,1,curva*1.7f)*(.67f+.24f*reflejo+.09f*golpe);
        Vector2 p = new Vector2(lado*(.087f+(.221f+.005f*onda)*curva-.012f*golpe),
          .49f+y*(.65f+.23f*barrera));
        Vector2 d = new Vector2(lado,2f*y).normalized * .79f;
        int n = vh.currentVertCount;
        Punto(vh,p+d*.041f,Tono(0x709da6,0));
        Punto(vh,p+d*.014f,Tono(0x709da6,.16f*a));
        Punto(vh,p+d*.006f,Tono(0x365964,.47f*a));
        Punto(vh,p,Tono(0xb8d2cd,a));
        Punto(vh,p-d*.008f,Tono(0x74a0ae,.57f*a));
        Punto(vh,p-d*.019f,Tono(0x608d9f,(.19f+.14f*reflejo)*a));
        Punto(vh,p-d*.05f,Tono(0x527d90,0));
        if (i>0) UnirFila(vh,n,7);
      }
    }
  }
}

// Escudo persistente. El lanzamiento hexagonal se dibuja aparte en CanalizadorVfx.
internal sealed class EscudoCanalizadorGrafico : MaskableGraphic
{
  private float tiempo;
  private float apertura;
  private float intensidad;

  internal void Animar(float dt, float visibilidad, float barrera, float alpha)
  {
    tiempo += dt;
    apertura = Mathf.SmoothStep(0f, 1f, visibilidad);
    intensidad = alpha * visibilidad * Mathf.Lerp(0.76f, 1f, Mathf.Clamp01(barrera / 24f));
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();
    Rect rect = rectTransform.rect;
    float pulso = 0.5f + 0.5f * Mathf.Sin(tiempo * 1.6f);
    float recorrido = Mathf.Repeat(tiempo * 0.24f, 1f) * 1.6f - 0.3f;
    float alto = rect.height * (0.46f + 0.54f * apertura);
    float avance = 0.12f * (1f - apertura) - 0.012f * pulso;
    Color azul = new Color(0.12f, 0.22f, 0.30f);
    Color turquesa = new Color(0.24f, 0.48f, 0.51f);
    Color luz = new Color(0.64f, 0.76f, 0.74f);

    void Punto(float x, float y, Color tono, float alfa)
    {
      tono.a = alfa * intensidad;
      vh.AddVert(new Vector2((x + avance) * rect.width, y * alto), tono, Vector2.zero);
    }

    // Secciones horizontales de un velo convexo, con el brillo concentrado en el filo.
    const int pasos = 48;
    const int columnas = 9;
    for (int i = 0; i <= pasos; ++i)
    {
      float u = i / (float)pasos;
      float y = u - 0.5f;
      float arco = 1f - 4f * y * y;
      float x = 0.16f - 0.54f * arco;
      float extremos = Mathf.Clamp01(arco * 2.6f);
      float onda = AccessibilitySettings.ReduceFlashes ? 0f : Mathf.Max(0f, 1f - Mathf.Abs(u - recorrido) * 5f);
      onda *= onda;
      float brillo = extremos * (0.59f + 0.12f * pulso + 0.29f * onda);
      float filo = 0.014f + 0.009f * onda;
      int n = vh.currentVertCount;
      Punto(x - 0.10f, y, azul, 0f);
      Punto(x - filo, y, turquesa, 0.39f * brillo);
      Punto(x, y, luz, brillo);
      Punto(x + filo, y, turquesa, 0.63f * brillo);
      Punto(x + 0.08f, y, azul, 0.22f * brillo);
      Punto(x + 0.12f, y, turquesa, 0.12f * brillo);
      Punto(x + 0.14f, y, luz, (0.24f + 0.56f * onda) * brillo);
      Punto(x + 0.16f, y, turquesa, 0.13f * brillo);
      Punto(x + 0.24f + 0.52f * arco, y, azul, 0f);
      if (i == 0) continue;
      for (int j = n; j < n + columnas - 1; ++j)
      {
        vh.AddTriangle(j - columnas, j, j + 1);
        vh.AddTriangle(j - columnas, j + 1, j + 1 - columnas);
      }
    }

    // Pequeño rombo de luz en el centro del arco interior.
    int centro = vh.currentVertCount;
    Punto(-0.24f, 0f, luz, 0.75f + 0.24f * pulso);
    Punto(-0.24f, 0.075f, turquesa, 0f);
    Punto(-0.15f, 0f, turquesa, 0.32f);
    Punto(-0.24f, -0.075f, turquesa, 0f);
    Punto(-0.33f, 0f, turquesa, 0.32f);
    for (int j = 0; j < 4; ++j)
      vh.AddTriangle(centro, centro + 1 + j, centro + 1 + (j + 1) % 4);
  }
}
