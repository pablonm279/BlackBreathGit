using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

// Arte y efectos 2D del encuentro 11. No cambia la Unidad, su huella o las reglas.
[DisallowMultipleComponent]
[DefaultExecutionOrder(90)]
public sealed class LamentosAspecto2D : MonoBehaviour
{
    const string Carpeta = "Lamentos2D/";
    const float ContactoVaina = 1.30f, ContactoGrito = Lamentodelbosque.InspiracionMs / 1000f;
    Unidad unidad, victima;
    Image anterior;
    UnidadPoseController poses;
    float esquiva;
    bool fallo, roce, critico;
    PoseCorporal ultimaPose, interrumpida;
    float salida;
    const float DuracionSalida = .19f;
    float hielo, condena;
    Transform entradaAnterior, entradaVisual;
    internal bool Cargando => activo && !golpe;
    internal bool Exhalando => activo && golpe && gesto == TipoVFXArbolLamentos.Lamento;
    internal bool Visible => ocultando && plano && plano.activeInHierarchy;

    // Los estados se dibujan alrededor de la madera, sin incluir la copa en la altura corporal.
    internal Vector3 PuntoVisual(float altura) =>
        plano.transform.TransformPoint(new Vector3(-.135f, .026f + .61f * altura, 0));

    internal Vector3 CentroTexto => PuntoVisual(.72f);

    internal void Patina(float congelado, float condenado)
    {
        hielo = congelado;
        condena = condenado;
    }
    Vector3 ultimoContacto;
    bool hayContacto;
    internal Transform PuntoCalavera { get; private set; }
    internal Transform PuntoGarra { get; private set; }
    BosqueLamina tronco, copa, brazo, garra, sombra;
    GameObject plano, blanco;
    Transform ultimoCentro;
    float fase, accion, finAgarre, caida, colorOriginal = 1;
    int cuadro;
    float hpAnterior = -1f, restanteGolpe, atento, rigidez;
    const float DuracionGolpe = .38f;
    bool golpe, inicioArrastre, activo, ocultando;
    TipoVFXArbolLamentos gesto;

    internal static LamentosAspecto2D Instalar(Unidad u)
    {
        if (!u || !u.bGrande || !u.TryGetComponent(out AtaqueVaina _) ||
            !u.TryGetComponent(out Lamentodelbosque _) || !u.TryGetComponent(out CrecimientoEspinoso _)) return null;
        if (u.TryGetComponent(out LamentosAspecto2D existente)) return existente;
        if (!Resources.Load<Texture2D>(Carpeta + "LamentosTronco")) return null;
        var c = u.gameObject.AddComponent<LamentosAspecto2D>();
        c.unidad = u;
        c.poses = u.GetComponent<UnidadPoseController>();
        return c;
    }

    bool PrepararPlanos()
    {
        if (!unidad || !unidad.uImage || !unidad.uImage.canvas || !unidad.CasillaPosicion) return false;
        if (!unidad.CasillaPosicion.ladoGO || !unidad.CasillaPosicion.ladoGO.TryGetComponent(out LadoManager lado)) return false;
        ultimoCentro = lado.ObtenerCasillaPorIndex(1, 3)?.transform;
        if (!ultimoCentro) return false;
        bool calidadBaja = GraphicsQuality.Current.particleSteps >= 1f;
        var tex1 = Resources.Load<Texture2D>(Carpeta + "LamentosTronco");
        var tex2 = Resources.Load<Texture2D>(Carpeta + "LamentosCopa");
        var tex3 = Resources.Load<Texture2D>(Carpeta + "LamentosBrazo");
        var shader = ShaderCache.Find("Sprites/Default");
        if (!tex1 || !tex2 || !tex3 || !shader) return false;
        anterior = unidad.uImage;
        plano = new GameObject("Lamentos 2D - capas visuales") { hideFlags = HideFlags.DontSave, layer = unidad.gameObject.layer };
        copa = new BosqueLamina(plano.transform, "Copa de hoja oscura", shader, tex2, calidadBaja ? 16 : 32, calidadBaja ? 6 : 12);
        tronco = new BosqueLamina(plano.transform, "Tronco y raíces", shader, tex1, calidadBaja ? 40 : 72, calidadBaja ? 24 : 40);
        // Una única superficie continua, dividida en la muñeca para ordenar solo los dedos.
        // Conservar la misma cuadrícula y muestrear la misma columna de UV a ambos lados.
        int paso = calidadBaja ? 1 : 2;
        brazo = new BosqueLamina(plano.transform, "Rama trasera", shader, tex3, 28*paso, 6*paso, .30f, 1f);
        garra = new BosqueLamina(plano.transform, "Extremo de Vaina", shader, tex3, 12*paso, 6*paso, 0f, .30f);
        sombra = new BosqueLamina(plano.transform, "Contacto de las raíces", shader, Texture2D.whiteTexture, 20, 8);
        PuntoCalavera = new GameObject("Ancla calavera - Lamento").transform;
        PuntoCalavera.SetParent(plano.transform, false);
        PuntoCalavera.localPosition = boca;
        PuntoGarra = new GameObject("Ancla de la garra").transform;
        PuntoGarra.SetParent(plano.transform, false);
        PuntoGarra.localPosition = nudo;
        entradaVisual = new GameObject("Impacto en la corteza").transform;
        entradaVisual.SetParent(plano.transform, false);
        return true;
    }

    internal bool Casteo(TipoVFXArbolLamentos tipo)
    {
        if (!isActiveAndEnabled || (!plano && !PrepararPlanos()) || (!ocultando && !AlinearPlanos())) return false;
        gesto = tipo;
        accion = 0;
        cuadro = Time.frameCount;
        golpe = inicioArrastre = false;
        finAgarre = ContactoVaina + .11f;
        hayContacto = fallo = roce = critico = false;
        salida = 0;
        blanco = null;
        victima = null;
        activo = true;
        LamentosRitual2D.Carga(this, tipo, tipo == TipoVFXArbolLamentos.Lamento ? ContactoGrito : ContactoVaina);
        return true;
    }

    internal bool Latigazo(GameObject objetivo)
    {
        if (!plano || !activo || !objetivo || gesto != TipoVFXArbolLamentos.Vaina) return false;
        blanco = objetivo;
        victima = objetivo.GetComponent<Unidad>();
        return true;
    }

    internal void ResultadoVaina(int resultado)
    {
        fallo = resultado <= 0;
        roce = resultado == 1;
        critico = resultado == 3;
    }

    internal void Esquivar()
    {
        if (isActiveAndEnabled && unidad && unidad.HP_actual > 0) esquiva = .48f;
    }

    internal void ResolvioVaina()
    {
        if (!activo || gesto != TipoVFXArbolLamentos.Vaina) return;
        accion = ContactoVaina;
        cuadro = Time.frameCount;
        golpe = true;
        if (fallo || roce) finAgarre = ContactoVaina;
        else if (critico) finAgarre = ContactoVaina + .21f;
        inicioArrastre = victima && victima.HP_actual > 0 && victima.CasillaForzadoaMover != null;
    }

    internal void ResolvioLamento()
    {
        if (!activo || gesto != TipoVFXArbolLamentos.Lamento || !PuntoCalavera) return;
        accion = ContactoGrito;
        cuadro = Time.frameCount;
        golpe = true;
        var pose = PoseActual();
        PuntoCalavera.localPosition = pose.Punto(boca);
        LamentosRitual2D.SoltarLamento(this);
    }

    internal void ResolvioCrecimiento()
    {
        if (!activo || gesto != TipoVFXArbolLamentos.Crecimiento) return;
        accion = ContactoVaina;
        cuadro = Time.frameCount;
        golpe = true;
    }

    void OnDisable()
    {
        activo = false;
        if (unidad && entradaVisual && unidad.puntoEntrante == entradaVisual)
            unidad.puntoEntrante = entradaAnterior;
        hielo = condena = salida = 0;
        if (plano) plano.SetActive(false);
        if (ocultando && anterior && anterior.canvasRenderer) anterior.canvasRenderer.SetAlpha(colorOriginal);
        hpAnterior = -1f;
        restanteGolpe = esquiva = caida = atento = rigidez = 0f;
        ocultando = false;
    }

    void OnDestroy()
    {
        tronco?.Liberar(); copa?.Liberar(); brazo?.Liberar(); garra?.Liberar(); sombra?.Liberar();
        if (plano) Destroy(plano);
    }

    static float T(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    static float Pulso(float t, float centro, float antes, float despues) =>
        T(centro - antes, centro, t) * (1 - T(centro, centro + despues, t));

    bool AlinearPlanos()
    {
        if (!unidad || !anterior || !anterior.isActiveAndEnabled || !anterior.canvas || !anterior.canvasRenderer ||
            !ultimoCentro || !unidad.CasillaPosicion)
            return false;
        // La pose de ataque del atlas oculto inclina su RectTransform y lo endereza
        // en un solo cuadro. Mantener el apoyo del árbol mientras se articula la malla.
        if (ocultando && (activo || unidad.HP_actual <= 0)) return true;
        var canvas = anterior.canvas;
        // Medir siempre sobre el atlas base para no realimentar la escala del árbol.
        var secuencia = SecuenciaNPC.De(unidad);
        var pie = secuencia != null ? secuencia.PuntoAtlas(0) : VfxKit.Pecho(unidad, 0);
        var eje = (secuencia != null ? secuencia.PuntoAtlas(1) : VfxKit.Pecho(unidad, 1)) - pie;
        if (eje.sqrMagnitude < .000001f) return false;
        var giro = Quaternion.LookRotation(canvas.transform.forward, eje);
        // El eje de la columna trasera es x=1. Las cinco raíces jugables ocupan x=3.
        // El apoyo se registra en la madera, excluyendo la rama que vuela sobre los héroes.
        float frontal = VfxKit.Frente(unidad) > 0 ? -1f : 1f;
        float escala = eje.magnitude * 1.54f;
        var apoyo = pie + (ultimoCentro.position - unidad.CasillaPosicion.transform.position);
        apoyo += giro * new Vector3(frontal * .385f, -.08f, 0) * escala;
        plano.transform.SetPositionAndRotation(apoyo, giro);
        plano.transform.localScale = new Vector3(frontal * escala, escala, escala) * Altura;
        return true;
    }

    void LateUpdate()
    {
        if (!plano && !PrepararPlanos()) return;
        if (!AlinearPlanos())
        {
            OnDisable();
            return;
        }
        // El Graphic y su área de selección siguen existiendo; solo ocultamos el dibujo antiguo.
        float alphaActual = anterior.canvasRenderer.GetAlpha();
        if (!ocultando || alphaActual > .0001f) colorOriginal = alphaActual;
        if (!ocultando)
        {
            entradaAnterior = unidad.puntoEntrante;
            unidad.puntoEntrante = entradaVisual;
        }
        ocultando = true;
        anterior.canvasRenderer.SetAlpha(colorOriginal);
        float alphaHeredado = anterior.canvasRenderer.GetInheritedAlpha();
        anterior.canvasRenderer.SetAlpha(0);
        if (!plano.activeSelf) plano.SetActive(true);
        var canvas = anterior.canvas;
        float vida = unidad.HP_actual;
        bool muerto = vida <= 0;
        bool rigido = unidad.estado_congelado > 0 || unidad.estado_aturdido > 0;
        var batalla = BattleManager.Instance;
        bool pausa = batalla != null && batalla.PausaCombateActiva;
        if (!pausa)
        {
            float dt = Time.unscaledDeltaTime;
            // Una reducción real de HP produce el gesto, pero no cambia los tiempos ni el
            // feedback del impacto que ya da Unidad. No se anima al curarse ni al aparecer.
            if (!muerto && !rigido && hpAnterior >= 0 && vida + .001f < hpAnterior) restanteGolpe = DuracionGolpe;
            else restanteGolpe = Mathf.Max(0, restanteGolpe - dt);
            esquiva = muerto || rigido ? 0 : Mathf.Max(0, esquiva - dt);
            hpAnterior = vida;
            salida = Mathf.Max(0, salida - dt);
            if (activo && (rigido || muerto))
            {
                // La carga se apaga al instante. La madera conserva el impulso del último cuadro.
                interrumpida = ultimaPose;
                interrumpida.mano = PuntoGarra.localPosition;
                salida = DuracionSalida;
                activo = false;
            }
            if (muerto)
            {
                caida = Mathf.Min(1, caida + dt / 1.45f);
                restanteGolpe = 0f;
            }
            else caida = 0;
            if (!muerto && !rigido) fase += Time.deltaTime * UnidadAmbientMotionFx.ObtenerFactorRespiracion(unidad);
            if (activo && Time.frameCount != cuadro) accion += dt;
            if (activo && accion > (gesto == TipoVFXArbolLamentos.Lamento
                ? ContactoGrito + 2.85f : Mathf.Max(3.4f, finAgarre + .78f)))
                activo = false;
            bool enGuardia = (batalla && batalla.unidadActiva == unidad) || (poses && poses.EsObjetivoHostil);
            atento = Mathf.MoveTowards(atento, !muerto && !rigido && enGuardia ? 1f : 0f, dt * 3.4f);
            rigidez = Mathf.MoveTowards(rigidez, rigido && !muerto ? 1f : 0f, dt * 4f);
        }

        const int capa = 0; // Default, delante del fondo y detrás de las unidades y sus barras.
        Color tinte = anterior.color;
        if (hielo + condena > 0)
        {
            Color frio = Color.Lerp(new Color(.88f,.37f,.51f),new Color(.44f,.85f,1f),hielo/(hielo+condena));
            tinte *= Color.Lerp(Color.white,frio,Mathf.Clamp01(hielo+condena));
        }
        tinte.a *= alphaHeredado * (1 - T(.21f,.96f,caida));
        var pose = PoseActual();
        if (salida > 0)
            pose.Retener(interrumpida, T(0,DuracionSalida,salida));
        ultimaPose = pose;
        entradaVisual.localPosition = pose.Punto(new Vector3(-.103f,.362f,0));
        sombra.Apoyo(tinte.a, capa);
        copa.Dibujar(new Rect(-2.32f,.585f,2.92f,.75f), pose, tinte * new Color(.60f,.66f,.67f,1), capa, -11, true);
        tronco.Dibujar(new Rect(-1.58f,-.02f,2,1), pose, tinte * new Color(.83f,.81f,.83f,1), capa, -8, false);
        DibujarBrazo(tinte * new Color(.88f,.87f,.89f,1), pose, capa, canvas.sortingLayerID, canvas.sortingOrder);
        PuntoCalavera.localPosition = pose.Punto(boca);
    }

    const float Altura = 1.07f;
    // Coordenadas del lienzo a partir de la raíz central, en alturas de tronco.
    static readonly Vector3 boca = new Vector3(-.184f,.395f,0);
    static readonly Vector3 nudo = new Vector3(.088f,.37f,.01f);


    float AireActual()
    {
        float aire = Mathf.Sin(fase * 1.19f) * .018f + Mathf.Sin(fase * 2.23f + .7f) * .009f;
        float tension = Pulso(Mathf.Repeat(fase, 6.9f), 4.35f, 1.4f, 1.45f);
        return (aire + tension * .024f) * (1 - caida);
    }

    PoseCorporal PoseActual()
    {
        if (activo && gesto == TipoVFXArbolLamentos.Vaina && golpe && inicioArrastre && accion < ContactoVaina + 1.8f &&
            victima && victima.HP_actual > 0 && victima.CasillaForzadoaMover != null)
            finAgarre = Mathf.Max(finAgarre, accion + .09f);
        float tiempoGolpe = DuracionGolpe - restanteGolpe;
        float reaccion = restanteGolpe > 0 ? Pulso(tiempoGolpe,.092f,.16f,.286f) : 0;
        var p = new PoseCorporal();
        p.reloj = fase;
        p.viento = AireActual() * (1 - rigidez);
        float helado = Mathf.Min(hielo*1.22f,rigidez);
        float mareo = rigidez-helado;
        p.alto = p.viento*.22f + .017f*atento + .016f*helado - .063f*mareo;
        p.avance = p.viento*.25f - .028f*atento + helado*.025f - mareo*.054f;
        p.mandibula = -.035f + p.viento*.35f + .013f*atento;
        p.mano = new Vector3(-.403f-.045f*atento,.285f+.041f*atento + p.viento*.76f - .079f*mareo+.037f*helado,0);
        p.cierre = .12f + .23f*atento+.39f*helado;
        p.copa = .046f*mareo;
        p.mandibula -= .016f*helado;
        if (activo)
        {
            float contacto = gesto == TipoVFXArbolLamentos.Lamento ? ContactoGrito : ContactoVaina;
            float t = golpe ? accion : Mathf.Min(accion, contacto);
            if (gesto == TipoVFXArbolLamentos.Vaina)
            {
                float recoger = T(0,.68f,t)*(1-T(.88f,1.26f,t));
                float repliegue = roce ? .33f : critico ? .45f : .52f;
                float latigo = T(.88f,contacto,t)*(1-T(finAgarre,finAgarre+repliegue,t));
                float retroceso = Pulso(t,finAgarre+.34f,.25f,.38f);
                p.avance += .091f*recoger - .122f*latigo + .049f*retroceso;
                p.alto += -.04f*recoger+.018f*latigo-.025f*retroceso;
                p.arco += .07f*recoger-.042f*latigo;
                p.mano += new Vector3(.073f*recoger,.04f*recoger-.058f*retroceso,0);
                p.alcance = latigo;
                p.cierre += .43f*recoger - .28f*latigo;
                if (roce)
                {
                    p.arco += .088f*Pulso(t,contacto+.14f,.14f,.28f);
                    p.mano.y += .065f*retroceso;
                }
                else if (golpe && !fallo)
                {
                    p.cierre += (critico ? .98f : .76f)*T(1.30f,1.38f,t)*(1-T(finAgarre,finAgarre+.27f,t));
                    if (critico)
                    {
                        float tiron = Pulso(t,contacto+.18f,.18f,.45f);
                        p.avance += .086f*tiron;
                        p.copa -= .047f*tiron;
                        p.arco += .062f*tiron;
                    }
                }
                else if (fallo) p.mano.y -= .17f*retroceso;
                p.copa += -.05f*recoger+.05f*latigo-.025f*retroceso;
            }
            else if (gesto == TipoVFXArbolLamentos.Crecimiento)
            {
                // Toma impulso antes de la alzada. El peso llega al suelo con la resolución.
                float impulso = Pulso(t,.19f,.19f,.32f);
                float levantar = T(.13f,.97f,t)*(1-T(1.04f,contacto,t));
                float plantar = T(1.075f,contacto,t)*(1-T(contacto+.095f,1.91f,t));
                float presion = Pulso(t,1.405f,.105f,.32f);
                float rebote = Pulso(t,1.83f,.25f,.42f);
                p.alto += .055f*levantar-.068f*plantar+.022f*rebote-.017f*impulso-.014f*presion;
                p.avance += -.046f*levantar-.079f*plantar;
                p.mano += new Vector3(-.265f*levantar-.30f*plantar+.047f*impulso,.19f*levantar+.042f*rebote-.05f*impulso,0);
                p.mano.y = Mathf.Lerp(p.mano.y, .118f, plantar);
                // Los dedos se abren al plantar y muerden la tierra antes de soltar.
                p.cierre += .49f*levantar-.31f*plantar+.28f*Pulso(t,1.59f,.22f,.37f);
                p.arco = .055f*levantar+.035f*plantar-.034f*presion;
                p.copa = -.046f*levantar + .054f*Pulso(t,1.44f,.25f,.65f) - .011f*Pulso(t,2.11f,.32f,.51f);
                p.raices = plantar;
                p.alzar = levantar;
            }
            else
            {
                float aspirar = T(.02f,1.53f,t)*(1-T(1.64f,2.02f,t));
                // El bramido sostiene dos acentos hasta el primer segundo y luego queda el eco.
                float voz = t - contacto;
                float sostener = T(-.29f,.09f,voz) * (1 - T(1.53f,2.32f,voz));
                float aullar = sostener * (.83f + .17f*Pulso(voz,.38f,.36f,.32f)
                    + .14f*Pulso(voz,.88f,.24f,.35f));
                float agotar = Pulso(voz,2.29f,.62f,.56f);
                p.alto += .06f*aspirar + .014f*aullar - .045f*agotar;
                p.avance += .06f*aspirar - .101f*aullar + .035f*agotar;
                p.mandibula += -.022f*aspirar+.089f*aullar;
                p.copa = -.06f*aspirar+.037f*T(-.14f,.39f,voz)*(1-T(1.46f,2.39f,voz)) - .013f*agotar;
                p.mano += new Vector3(.055f*aspirar-.075f*aullar,-.043f*aspirar-.032f*agotar,0);
                // Al abrir la mandíbula, el hombro y la muñeca bajan en un arco independiente.
                p.grito = T(-.46f,.20f,voz)*(1-T(1.61f,2.64f,voz));
                p.mano.y -= .139f*p.grito;
                p.arco -= .041f*p.grito;
                p.cierre += .43f*aspirar-.23f*aullar;
            }
        }
        float apartar = esquiva>0 ? Pulso(.48f-esquiva,.16f,.16f,.32f) : 0;
        p.avance += .068f*reaccion+.105f*apartar;
        p.alto -= .043f*reaccion-.027f*apartar;
        p.copa -= .045f*reaccion;
        p.mano += new Vector3(.091f*reaccion+.11f*apartar,-.055f*reaccion+.1f*apartar,0);
        p.mandibula += .023f*reaccion;
        if (activo && gesto == TipoVFXArbolLamentos.Lamento && reaccion > 0)
            p.mandibula = Mathf.Min(.088f, p.mandibula);
        p.quiebre = T(.02f,.9f,caida);
        p.mandibula += .062f*Pulso(caida,.28f,.28f,.42f);
        p.copa += .17f*T(.27f,1,caida);
        p.mano = Vector3.Lerp(p.mano, new Vector3(-.39f,.128f,0),T(.11f,.69f,caida));
        return p;
    }


    void DibujarBrazo(Color tinte, PoseCorporal p, int fondo, int normal, int orden)
    {
        Vector3 inicio = p.Punto(nudo);
        // Mantener el hombro bajo la mandíbula aun durante el impulso.
        Vector3 mano = p.mano;
        float impulso = T(.025f,.28f,p.alcance);
        if (activo && golpe && gesto == TipoVFXArbolLamentos.Vaina)
        {
            // Al recoger, la muñeca debe replegarse por debajo del mentón hasta volver a guardia.
            float bajar = (1 - T(.25f,.65f,p.alcance)) * (1 - T(finAgarre+.55f,finAgarre+.95f,accion));
            mano.y -= .055f*bajar;
            impulso = Mathf.Max(impulso,bajar*.82f);
        }
        inicio.y -= .176f*p.grito + .157f*impulso + .069f*p.raices + .155f*T(0,.35f,p.alzar);
        inicio.x += .049f*impulso;
        if (activo && gesto == TipoVFXArbolLamentos.Vaina)
        {
            if (blanco && blanco.activeInHierarchy)
            {
                ultimoContacto = LamentosRitual2D.Centro(blanco);
                hayContacto = true;
            }
            if (hayContacto)
                mano = Vector3.Lerp(mano, plano.transform.InverseTransformPoint(ultimoContacto), p.alcance);
        }
        PuntoGarra.localPosition = mano;
        // La rama nace siempre detrás del tronco (orden -8). Solo en Vaina, una vez
        // libre de la silueta, la mano puede envolver al blanco en su propia capa.
        brazo.Tender(inicio, mano, p, tinte, fondo, -9);
        bool delante = hayContacto && p.alcance > .27f && mano.x < -.65f;
        int ordenFrente = orden + 5;
        // En las filas próximas a cámara el héroe puede estar por delante del jefe.
        // El roce y el impacto envuelven al blanco. Si esquiva, los dedos pasan por detrás.
        if (delante && victima && victima.uImage && victima.uImage.canvas)
        {
            Canvas lienzo = victima.uImage.canvas;
            normal = lienzo.sortingLayerID;
            ordenFrente = !golpe || fallo ? lienzo.sortingOrder - 1 : Mathf.Max(ordenFrente, lienzo.sortingOrder + 1);
        }
        garra.Tender(inicio, mano, p, tinte, delante ? normal : fondo,
            delante ? Mathf.Clamp(ordenFrente,-32760,32760) : -9);
    }

    struct PoseCorporal
    {
        public float alto, avance, viento, reloj, copa, mandibula, arco, cierre, alcance, raices, alzar, grito, quiebre;
        public Vector3 mano;

        public void Retener(PoseCorporal desde, float peso)
        {
            mano = Vector3.Lerp(mano,desde.mano,peso);
            alto = Mathf.Lerp(alto,desde.alto,peso);
            avance = Mathf.Lerp(avance,desde.avance,peso);
            copa = Mathf.Lerp(copa,desde.copa,peso);
            mandibula = Mathf.Lerp(mandibula,desde.mandibula,peso);
            cierre = Mathf.Lerp(cierre,desde.cierre,peso);
            alcance = desde.alcance*peso;
            raices = desde.raices*peso;
            alzar = desde.alzar*peso;
            grito = desde.grito*peso;
            arco = desde.arco*peso;
        }

        public Vector3 Punto(Vector3 v)
        {
            float y = v.y;
            float peso = T(.075f,.58f,y);
            float dosel = T(.48f,.74f,y);
            float lejania = T(.24f,1.65f,-v.x);
            float cara = (1-T(.105f,.23f,Mathf.Abs(v.x-boca.x))) * (1-T(.09f,.194f,Mathf.Abs(y-boca.y)));
            // Abrir la mandíbula desde la comisura. Mantener el cráneo y la base de la raíz sólidos.
            v.y += cara * mandibula * (T(-.056f,.045f,y-boca.y)-.68f);
            v.x += avance * peso * (1-.34f*dosel);
            v.y += alto * peso * (1-.43f*dosel);
            v.x -= raices * .045f * T(.08f,.24f,-v.x) * (1-T(.07f,.22f,y));
            v.y -= dosel * (copa*(.42f+.58f*lejania) - viento*lejania*.7f);
            if (quiebre>0)
            {
                float angulo = quiebre*.49f*T(0,.32f,y);
                float dx = v.x+.09f;
                v.x -= dx*(1-Mathf.Cos(angulo))+y*Mathf.Sin(angulo);
                v.y += Mathf.Max(-y*.68f,dx*Mathf.Sin(angulo)-y*(1-Mathf.Cos(angulo)));
            }
            return v;
        }
    }


    sealed class BosqueLamina
    {
        
        readonly Mesh malla;
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly Vector3[] vertices;
        readonly Vector2[] uv;
        readonly Color32[] colores;
        readonly int nx, ny;

        public BosqueLamina(Transform padre,string nombre,Shader shader,Texture2D tex,int columnas,int filas,float desde=0f,float hasta=1f)
        {
            var hijo=new GameObject(nombre) { hideFlags=HideFlags.DontSave, layer=padre.gameObject.layer };
            hijo.transform.SetParent(padre,false);
            material=new Material(shader) { hideFlags=HideFlags.DontSave,mainTexture=tex };
            malla=new Mesh { name=nombre,hideFlags=HideFlags.DontSave };
            malla.MarkDynamic();
            renderer=hijo.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            hijo.AddComponent<MeshFilter>().sharedMesh=malla;
            nx=columnas;ny=filas;
            vertices=new Vector3[(nx+1)*(ny+1)];
            uv=new Vector2[vertices.Length];
            colores=new Color32[vertices.Length];
            int[] tris=new int[nx*ny*6];
            for(int y=0;y<=ny;y++) for(int x=0;x<=nx;x++)
            {
                int i=y*(nx+1)+x;
                uv[i]=new Vector2(Mathf.Lerp(desde,hasta,x/(float)nx),y/(float)ny);
                if(x==nx||y==ny) continue;
                int j=(y*nx+x)*6;
                tris[j]=i;tris[j+1]=i+nx+1;tris[j+2]=i+1;
                tris[j+3]=i+1;tris[j+4]=i+nx+1;tris[j+5]=i+nx+2;
            }
            malla.vertices=vertices;malla.uv=uv;malla.triangles=tris;
        }

        public void Dibujar(Rect caja, PoseCorporal pose, Color tinte, int capa, int orden, bool posterior)
        {
            for (int i=0; i<vertices.Length; ++i)
            {
                Vector2 p = uv[i];
                Vector3 v = new Vector3(caja.x+p.x*caja.width, caja.y+p.y*caja.height, 0);
                float haciaFuera = Mathf.Max(0,-v.x-.34f);
                if (posterior)
                {
                    v.z = .19f + .08f*p.y;
                    v.x += .016f*Mathf.Sin(pose.reloj*.93f+3*p.x);
                    v.y += pose.copa*.37f - pose.viento*.22f;
                }
                else
                {
                    // La rama sale del plano del tronco hacia cámara. La raíz conserva el ancho original.
                    float techo = T(.24f,.52f,v.y)*haciaFuera;
                    v.x -= techo*.96f;
                    v.z = -techo*.10f;
                    v.y += techo*.069f;
                    // Arrastre de los colgantes, sin mover su unión con la rama.
                    float musgo = (1-T(.50f,.72f,v.y))*T(.30f,.52f,v.y)*T(.05f,.33f,haciaFuera);
                    v.x += musgo*.025f*Mathf.Sin(pose.reloj*1.73f+p.x*17f);
                }
                vertices[i] = pose.Punto(v);
                // Reservar los planos de luz de la cara al oscurecer la madera.
                float rostro = posterior ? 0 : 1-T(.09f,.215f,Vector2.Distance(v,boca));
                colores[i] = tinte * new Color(1+.14f*rostro,1+.14f*rostro,1+.13f*rostro,1);
            }
            Enviar(capa,orden,tinte.a>.002f);
        }

        public void Tender(Vector3 raiz, Vector3 mano, PoseCorporal pose, Color tinte, int capa, int orden)
        {
            // La palma está en u=.20. Al lanzar la vaina crece el tallo, los dedos mantienen su longitud.
            Vector3 d = mano-raiz;
            float largo = Mathf.Max(.01f, new Vector2(d.x,d.y).magnitude);
            Vector3 eje = new Vector3(d.x,d.y,0)/largo;
            Vector3 normal = new Vector3(eje.y,-eje.x,0);
            float flexion = .024f + pose.arco + .051f*Mathf.Sin(pose.alcance*Mathf.PI);
            float despegar = Mathf.Max(T(.02f,.24f,pose.alcance),pose.alzar);
            for (int i=0; i<vertices.Length; ++i)
            {
                Vector2 p = uv[i];
                float t = (1-p.x)/.80f;
                float hastaMano = Mathf.Min(t,1);
                float dedos = T(.67f,1.21f,t);
                float curva = Mathf.Sin(hastaMano*Mathf.PI);
                // El codo despega recién fuera del tronco. La muñeca permanece sobre el blanco.
                float salida = T(.13f,.46f,hastaMano);
                float codo = Mathf.Lerp(1,salida,despegar);
                float vuelo = pose.alcance*curva*salida;

                float ancho = (.225f+.043f*pose.alcance)*(1-.55f*pose.cierre*dedos);
                float cerrar = dedos*pose.cierre;
                Vector3 v = raiz + d*hastaMano + eje*(Mathf.Max(0,t-1)*.63f*(1-.34f*cerrar));
                v += normal*(curva*flexion*codo+(p.y-.47f)*ancho-.035f*dedos*(1-pose.alcance));
                v.y += vuelo*.09f;
                v.y -= (1-codo)*hastaMano*Mathf.Max(0,d.y);
                // El codo de la siembra pasa por debajo de los colmillos.
                // La mano sube al final de la rama y conserva la altura de su punto de carga.
                if (pose.alzar>0)
                {
                    float bajo = raiz.y - .054f*curva;
                    float cuna = Mathf.Lerp(bajo,mano.y,T(.39f,1f,hastaMano));
                    float borde = normal.y*((p.y-.47f)*ancho-.035f*dedos);
                    float falanges = eje.y*Mathf.Max(0,t-1)*.63f*(1-.34f*cerrar);
                    v.y = Mathf.Lerp(v.y,cuna+borde+falanges,T(0,.25f,pose.alzar));
                }
                v.z -= curva*.085f;
                vertices[i] = v;
                Color c = tinte;
                // Fundir el hombro en diagonal siguiendo la veta de la raíz.
                float empalme = t*largo + (p.y-.48f)*.15f;
                c.a *= T(.022f,.103f+.102f*despegar,empalme);
                colores[i] = c;
            }
            Enviar(capa,orden,tinte.a>.002f && largo>.01f);
        }

        public void Apoyo(float alpha,int capa)
        {
            for(int i=0;i<vertices.Length;i++)
            {
                Vector2 p=uv[i]*2-Vector2.one;
                vertices[i]=new Vector3(-.09f+p.x*.59f,.015f+p.y*.068f,0);
                colores[i]=new Color(.035f,.012f,.01f,alpha*.72f*(1-T(.15f,1,p.sqrMagnitude)));
            }
            Enviar(capa,-12,alpha>.002f);
        }


        void Enviar(int capa,int orden,bool mostrar)
        {
            if (!mostrar) { renderer.enabled=false; return; }
            malla.vertices=vertices; malla.colors32=colores; malla.RecalculateBounds();
            renderer.sortingLayerID=capa;
            renderer.sortingOrder=orden;
            renderer.enabled=true;
        }

        public void Liberar() { Object.Destroy(malla); Object.Destroy(material); }
    }
}
