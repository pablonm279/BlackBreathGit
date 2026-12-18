using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

// Arte y efectos 2D del encuentro 11. No cambia la Unidad, su huella o las reglas.
[DisallowMultipleComponent]
[DefaultExecutionOrder(90)]
public sealed class LamentosAspecto2D : MonoBehaviour
{
    const string Carpeta = "Lamentos2D/";
    const float ContactoVaina = 1.30f, ContactoGrito = 2f;
    Unidad unidad, victima;
    Image anterior;
    Sprite arteOriginal;
    BosqueLamina calavera;
    internal Transform PuntoCalavera { get; private set; }
    bool calidadBaja;
    BosqueLamina tronco, copa, brazo, eco;
    GameObject plano, blanco;
    Transform ultimoCentro;
    float fase, accion, finAgarre, caida, colorOriginal = 1;
    int cuadro;
    float hpAnterior = -1f, restanteGolpe, atento, rigidez;
    const float DuracionGolpe = .38f;
    bool golpe, inicioArrastre, activo, ocultando;
    TipoVFXArbolLamentos gesto;
    Vector3 correccionAncla;
    float frontal = 1f;

    internal static LamentosAspecto2D Instalar(Unidad u, Sprite arteOriginal)
    {
        if (!u || !u.bGrande || !u.TryGetComponent(out AtaqueVaina _) ||
            !u.TryGetComponent(out Lamentodelbosque _) || !u.TryGetComponent(out CrecimientoEspinoso _)) return null;
        if (u.TryGetComponent(out LamentosAspecto2D existente)) return existente;
        if (!Resources.Load<Texture2D>(Carpeta + "LamentosTronco")) return null;
        var c = u.gameObject.AddComponent<LamentosAspecto2D>();
        c.unidad = u;
        c.arteOriginal = arteOriginal;
        return c;
    }

    bool PrepararPlanos()
    {
        if (!unidad || !unidad.uImage || !unidad.uImage.canvas || !unidad.CasillaPosicion) return false;
        if (!unidad.CasillaPosicion.ladoGO || !unidad.CasillaPosicion.ladoGO.TryGetComponent(out LadoManager lado)) return false;
        ultimoCentro = lado.ObtenerCasillaPorIndex(3, 3)?.transform;
        if (!ultimoCentro) return false;
        calidadBaja = GraphicsQuality.Current.particleSteps >= 1f;
        var tex1 = Resources.Load<Texture2D>(Carpeta + "LamentosTronco");
        var tex2 = Resources.Load<Texture2D>(Carpeta + "LamentosCopa");
        var tex3 = Resources.Load<Texture2D>(Carpeta + "LamentosBrazo");
        var shader = ShaderCache.Find("Sprites/Default");
        if (!tex1 || !tex2 || !tex3 || !shader) return false;
        anterior = unidad.uImage;
        plano = new GameObject("Lamentos 2D - capas visuales") { hideFlags = HideFlags.DontSave, layer = unidad.gameObject.layer };
        copa = new BosqueLamina(plano.transform, "Copa de hoja oscura", shader, tex2, calidadBaja ? 11 : 22, calidadBaja ? 4 : 8);
        tronco = new BosqueLamina(plano.transform, "Tronco y raíces", shader, tex1, calidadBaja ? 15 : 30, calidadBaja ? 6 : 12);
        brazo = new BosqueLamina(plano.transform, "Rama frontal", shader, tex3, calidadBaja ? 13 : 26, calidadBaja ? 4 : 8);
        eco = new BosqueLamina(plano.transform, "Bruma del tronco", shader, Texture2D.whiteTexture, calidadBaja ? 18 : 38, 8);
        PuntoCalavera = new GameObject("Ancla calavera - Lamento").transform;
        PuntoCalavera.SetParent(plano.transform, false);
        PuntoCalavera.localPosition = boca;
        if (arteOriginal && arteOriginal.texture)
        {
            Vector4 ext = UnityEngine.Sprites.DataUtility.GetOuterUV(arteOriginal);
            // Extraer solo la calavera central del arte original, sin generar otro sprite ni usar un plano de la pose.
            Rect uv = Rect.MinMaxRect(Mathf.Lerp(ext.x, ext.z, .498f), Mathf.Lerp(ext.y, ext.w, .432f),
                Mathf.Lerp(ext.x, ext.z, .627f), Mathf.Lerp(ext.y, ext.w, .579f));
            calavera = new BosqueLamina(plano.transform, "Calavera espectral", shader, arteOriginal.texture, 10, 10, uv);
        }
        return true;
    }

    internal bool Casteo(TipoVFXArbolLamentos tipo)
    {
        if (!isActiveAndEnabled || (!plano && !PrepararPlanos()) || !AlinearPlanos()) return false;
        gesto = tipo;
        accion = 0;
        cuadro = Time.frameCount;
        golpe = inicioArrastre = false;
        finAgarre = ContactoVaina + .11f;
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

    internal void ResolvioVaina()
    {
        if (!activo || gesto != TipoVFXArbolLamentos.Vaina) return;
        accion = ContactoVaina;
        cuadro = Time.frameCount;
        golpe = true;
        inicioArrastre = victima && victima.HP_actual > 0 && victima.CasillaForzadoaMover != null;
    }

    internal void ResolvioLamento()
    {
        if (!activo || gesto != TipoVFXArbolLamentos.Lamento || !PuntoCalavera) return;
        accion = ContactoGrito;
        cuadro = Time.frameCount;
        golpe = true;
        var pose = PoseActual();
        PuntoCalavera.localPosition = CentroCalavera(pose, AireActual());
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
        if (plano) plano.SetActive(false);
        if (ocultando && anterior && anterior.canvasRenderer) anterior.canvasRenderer.SetAlpha(colorOriginal);
        hpAnterior = -1f;
        restanteGolpe = 0f;
        ocultando = false;
    }

    void OnDestroy()
    {
        tronco?.Liberar(); copa?.Liberar(); brazo?.Liberar(); eco?.Liberar(); calavera?.Liberar();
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
        var canvas = anterior.canvas;
        var pie = VfxKit.Pecho(unidad, 0);
        var eje = VfxKit.Pecho(unidad, 1) - pie;
        if (eje.sqrMagnitude < .000001f) return false;
        var giro = Quaternion.LookRotation(canvas.transform.forward, eje);
        // Mantiene el escenario 2D de QA detrás de las raíces jugables. No desplaza la unidad ni su casilla.
        correccionAncla = ultimoCentro.position - unidad.CasillaPosicion.transform.position;
        if (VfxKit.Frente(unidad) > 0) correccionAncla = Vector3.zero;
        frontal = VfxKit.Frente(unidad) > 0 ? -1f : 1f;
        plano.transform.SetPositionAndRotation(pie + correccionAncla, giro);
        float escala = eje.magnitude * 1.54f;
        plano.transform.localScale = new Vector3(frontal * escala, escala, escala);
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
            hpAnterior = vida;
            if (muerto)
            {
                caida = Mathf.Min(1, caida + dt / 1.45f);
                activo = false;
                restanteGolpe = 0f;
            }
            else caida = 0;
            if (!muerto && !rigido) fase += Time.deltaTime * UnidadAmbientMotionFx.ObtenerFactorRespiracion(unidad);
            else activo = false;
            if (activo && Time.frameCount != cuadro) accion += dt;
            if (activo && accion > 3.4f && (gesto != TipoVFXArbolLamentos.Vaina ||
                !(inicioArrastre && victima && victima.CasillaForzadoaMover != null)))
                activo = false;
            atento = Mathf.MoveTowards(atento, !muerto && !rigido && batalla && batalla.unidadActiva == unidad ? 1f : 0f, dt * 3.4f);
            rigidez = Mathf.MoveTowards(rigidez, rigido && !muerto ? 1f : 0f, dt * 4f);
        }

        int capa = SortingLayer.NameToID("Unidades");
        int normal = canvas.sortingLayerID;
        int orden = canvas.sortingOrder;
        Color tinte = anterior.color;
        tinte.a *= alphaHeredado * (1 - caida);
        // Conserva la silueta, las texturas y el ancla de la implementación 2D anterior.
        var pose = PoseActual();
        float aire = AireActual();
        float relojGrito = golpe ? accion : Mathf.Min(accion, ContactoGrito);
        float cargaGrito = activo && gesto == TipoVFXArbolLamentos.Lamento ? Pulso(relojGrito, ContactoGrito, 1.05f, .66f) : 0;
        copa.Dibujar(new Rect(-1.50f,.87f,2.18f,.54f), pose, aire * 2.15f, tinte * new Color(.78f,.86f,.8f,1), capa, -109,
            giro: pose.giroCopa, pivote: bisagraCopa, apertura: pose.aperturaCopa);
        tronco.Dibujar(new Rect(-1.93f,0,2.45f,1.16f), pose, aire, tinte * new Color(.81f,.93f,.89f,1), capa, -108);
        DibujarBrazo(tinte, pose, aire, capa, normal, orden);
        PuntoCalavera.localPosition = CentroCalavera(pose, aire);
        calavera?.Dibujar(new Rect(boca.x-.105f,boca.y-.145f,.228f,.24f), pose, aire*.30f,
            new Color(.62f,.84f,.78f,tinte.a*(.58f+.36f*cargaGrito)), capa, -106, true,
            pose.giroCalavera, boca, 0f, DesfaseCalavera(pose, aire));
        DibujarEco(tinte, capa);
    }

    static readonly Vector3 nudo = new Vector3(-.044f,.69f,0);
    static readonly Vector3 boca = new Vector3(.083f,.635f,0);
    static readonly Vector3 bisagraCopa = new Vector3(.17f,.88f,0);

    float AireActual()
    {
        float aire = Mathf.Sin(fase * 1.19f) * .018f + Mathf.Sin(fase * 2.23f + .7f) * .009f;
        float tension = Pulso(Mathf.Repeat(fase, 6.9f), 4.35f, 1.4f, 1.45f);
        return (aire + tension * .024f) * (1 - caida);
    }

    PoseCorporal PoseActual()
    {
        if (activo && gesto == TipoVFXArbolLamentos.Vaina && golpe && inicioArrastre &&
            victima && victima.HP_actual > 0 && victima.CasillaForzadoaMover != null)
            finAgarre = Mathf.Max(finAgarre, accion + .09f);
        float tiempoGolpe = DuracionGolpe - restanteGolpe;
        float reaccion = restanteGolpe > 0 ? Pulso(tiempoGolpe,.083f,.085f,.28f) : 0;
        return EvaluarPose(gesto, activo, golpe, accion, reaccion, caida, atento, rigidez, AireActual(), finAgarre);
    }

    static Vector3 DesfaseCalavera(PoseCorporal pose, float aire) =>
        new Vector3(pose.avanceCalavera, pose.alturaCalavera + aire*.30f, 0);

    static Vector3 CentroCalavera(PoseCorporal pose, float aire) =>
        pose.Punto(boca + DesfaseCalavera(pose, aire));

    void DibujarBrazo(Color tinte, PoseCorporal pose, float aire, int capa, int normal, int orden)
    {
        float ataque = 0;
        var baseRama = pose.Punto(nudo + new Vector3(0,aire*.39f,0));
        var punta = pose.Punto(new Vector3(-1.11f + pose.avanceBrazo,
            .54f + aire * 1.2f + pose.alturaBrazo, 0));
        if (activo && gesto == TipoVFXArbolLamentos.Vaina && blanco && blanco.activeInHierarchy)
        {
            float t = golpe ? accion : Mathf.Min(accion, ContactoVaina);
            ataque = T(.68f,ContactoVaina,t) * (1 - T(finAgarre,finAgarre + .46f,t));
            Vector3 contacto = victima ? VfxKit.Pecho(victima,.50f) : blanco.transform.position + Vector3.up * VfxKit.Cas * .24f;
            var contactoLocal = plano.transform.InverseTransformPoint(contacto);
            // Se preserva el contacto en coordenadas del blanco, aunque se incline el dibujo del jefe.
            punta = Vector3.Lerp(punta,Vector3.LerpUnclamped(baseRama,contactoLocal,1.18f),ataque);
        }
        float grosor = Mathf.Max(.091f, .17f + Mathf.Sin(fase * 1.3f) * .022f + pose.arcoBrazo * .41f);
        brazo.Tender(baseRama, punta, grosor, pose.arcoBrazo, tinte, ataque > .2f ? normal : capa,
            ataque > .2f ? Mathf.Min(32760, orden + 5) : -107);
    }

    void DibujarEco(Color tint, int capa)
    {
        eco.Decorar(fase, tint.a, capa, -105);
    }

    // Las poses deforman solo las mallas de dibujo; el apoyo y los colliders no se mueven.
    // El eje X negativo siempre mira al rival, antes del espejo que aplica AlinearPlanos.
    struct PoseCorporal
    {
        public float alto, inclinacion, compresion, giroCopa, aperturaCopa, alturaBrazo, avanceBrazo;
        public float arcoBrazo, giroCalavera, alturaCalavera, avanceCalavera;

        public Vector3 Punto(Vector3 p)
        {
            float peso = T(0, .84f, p.y);
            float arriba = p.y + alto * peso;
            // La madera se curva desde sus raíces, no se traslada en bloque.
            float x = p.x + inclinacion * peso * peso + (p.x + .02f) * compresion * peso;
            return new Vector3(x, arriba, p.z);
        }
    }

    static PoseCorporal EvaluarPose(TipoVFXArbolLamentos tipo, bool activo, bool impacto,
        float cursor, float golpeRecibido, float cayendo, float turno, float rigidez, float aire, float agarre)
    {
        var p = new PoseCorporal();
        p.alto = turno*.023f - rigidez*.031f;
        p.inclinacion = -.026f*turno + rigidez*.014f;
        p.giroCopa = -aire*.7f;
        p.alturaBrazo = .037f*turno - .05f*rigidez;
        if (activo)
        {
            float contacto = tipo == TipoVFXArbolLamentos.Lamento ? ContactoGrito : ContactoVaina;
            // Nunca comienza la recuperación antes de que la lógica confirme el momento real del impacto.
            float t = impacto ? cursor : Mathf.Min(cursor, contacto);
            if (tipo == TipoVFXArbolLamentos.Vaina)
            {
                // Carga de costado: recoge la rama, dobla el tronco hacia atrás y azota hacia el objetivo.
                float torsion = T(0,.53f,t) * (1 - T(.63f,1.11f,t));
                float tension = T(.67f,contacto,t) * (1 - T(agarre,agarre+.40f,t));
                float regreso = Pulso(t,agarre+.24f,.12f,.37f);
                p.alto += -.104f*torsion + .064f*tension - .067f*regreso;
                p.inclinacion += .193f*torsion - .204f*tension + .091f*regreso;
                p.giroCopa += -.11f*torsion + .20f*tension - .12f*regreso;
                p.aperturaCopa += -.12f*torsion + .09f*tension;
                p.alturaBrazo += .19f*torsion - .035f*tension;
                p.avanceBrazo += .34f*torsion;
                p.arcoBrazo += .115f*torsion - .037f*tension;
                p.giroCalavera += .10f*torsion - .075f*tension;
            }
            else if (tipo == TipoVFXArbolLamentos.Crecimiento)
            {
                // Junta el follaje y se agacha; después golpea el suelo, abre la copa y se asienta.
                float agachar = T(.05f,.99f,t) * (1 - T(1.12f,contacto,t));
                float descargar = Pulso(t,contacto,.18f,.47f);
                float asentar = Pulso(t,1.79f,.17f,.30f);
                p.alto += -.18f*agachar + .10f*descargar - .041f*asentar;
                p.inclinacion += -.061f*agachar - .094f*descargar;
                p.compresion += -.12f*agachar + .062f*descargar;
                p.giroCopa += .075f*agachar - .048f*descargar;
                p.aperturaCopa += -.13f*agachar + .19f*descargar;
                p.alturaBrazo += .091f*agachar - .30f*descargar;
                p.avanceBrazo += .125f*agachar - .095f*descargar;
                p.arcoBrazo += .042f*agachar + .10f*descargar;
                p.giroCalavera += .19f*descargar;
                p.alturaCalavera -= .044f*descargar;
            }
            else if (tipo == TipoVFXArbolLamentos.Lamento)
            {
                // Inhala levantando la calavera y abriendo el dosel; proyecta el grito, luego retrocede.
                float alzar = T(.08f,1.52f,t) * (1 - T(1.66f,contacto+.15f,t));
                float gritar = Pulso(t,contacto,.28f,.46f);
                float ceder = Pulso(t,2.43f,.19f,.49f);
                p.alto += .146f*alzar + .075f*gritar - .089f*ceder;
                p.inclinacion += .085f*alzar - .195f*gritar + .085f*ceder;
                p.compresion += .04f*alzar;
                p.giroCopa += -.10f*alzar + .11f*gritar - .075f*ceder;
                p.aperturaCopa += .12f*alzar + .071f*gritar - .055f*ceder;
                p.alturaBrazo += .122f*alzar + .101f*gritar;
                p.avanceBrazo += .105f*alzar + .075f*gritar;
                p.avanceCalavera -= .078f*gritar;
                p.alturaCalavera += .081f*alzar + .036f*gritar - .032f*ceder;
                p.giroCalavera += .24f*alzar -.34f*gritar;
            }
        }

        // Reacción corta a HP real sin reemplazar la pose de la habilidad ni consumir Random.
        // Una unidad inmóvil tampoco cambia de casilla al recibir un impacto o al morir.
        p.alto -= .085f*golpeRecibido;
        p.inclinacion += .12f*golpeRecibido;
        p.giroCopa -= .187f*golpeRecibido;
        p.alturaBrazo -= .102f*golpeRecibido;
        p.avanceBrazo += .101f*golpeRecibido;
        p.giroCalavera += .14f*golpeRecibido;

        // La copa pesa y sigue al tronco cuando el árbol cede sobre su apoyo.
        float quiebre = T(0,.57f,cayendo);
        float hundir = T(.20f,1f,cayendo);
        p.alto -= .15f*quiebre + .37f*hundir;
        p.inclinacion -= .088f*quiebre + .28f*hundir;
        p.giroCopa += .08f*quiebre + .24f*hundir;
        p.aperturaCopa -= .13f*hundir;
        p.alturaBrazo -= .07f*quiebre + .20f*hundir;
        p.avanceBrazo += .15f*hundir;
        p.arcoBrazo -= .092f*hundir;
        p.giroCalavera += .30f*hundir;
        return p;
    }

    static Vector3 Girar(Vector3 v, float angulo)
    {
        float c = Mathf.Cos(angulo), s = Mathf.Sin(angulo);
        return new Vector3(v.x*c - v.y*s, v.x*s + v.y*c, v.z);
    }

    sealed class BosqueLamina
    {
        
        readonly Mesh malla;
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly Vector3[] vertices;
        readonly Vector2[] uv;
        readonly Vector2[] uvTextura;
        readonly Color32[] colores;
        readonly int nx, ny;

        public BosqueLamina(Transform padre,string nombre,Shader shader,Texture2D tex,int columnas,int filas, Rect? recorte=null)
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
            uvTextura=recorte.HasValue?new Vector2[vertices.Length]:uv;
            colores=new Color32[vertices.Length];
            int[] tris=new int[nx*ny*6];
            for(int y=0;y<=ny;y++) for(int x=0;x<=nx;x++)
            {
                int i=y*(nx+1)+x;
                uv[i]=new Vector2(x/(float)nx,y/(float)ny);
                if(recorte.HasValue) uvTextura[i]=recorte.Value.min+Vector2.Scale(recorte.Value.size,uv[i]);
                if(x==nx||y==ny) continue;
                int j=(y*nx+x)*6;
                tris[j]=i;tris[j+1]=i+nx+1;tris[j+2]=i+1;
                tris[j+3]=i+1;tris[j+4]=i+nx+1;tris[j+5]=i+nx+2;
            }
            malla.vertices=vertices;malla.uv=uvTextura;malla.triangles=tris;
        }

        public void Dibujar(Rect caja, PoseCorporal pose, float onda, Color tint, int capa, int orden,
            bool desvanecer = false, float giro = 0, Vector3 pivote = default, float apertura = 0, Vector3 desfase = default)
        {
            for(int i=0;i<vertices.Length;++i)
            {
                Vector2 p=uv[i];
                float fx=(1-p.x)*(1-p.x), fy=Mathf.SmoothStep(0,1,p.y);
                Vector3 v = new Vector3(caja.x + p.x*caja.width + onda*.61f*fy*fx,
                    caja.y + p.y*caja.height + onda*fy*(fx*.72f+.28f), 0);
                Vector3 local = v - pivote;
                local.x *= 1f + apertura;
                vertices[i] = pose.Punto(pivote + (giro != 0 ? Girar(local,giro) : local) + desfase);
                Color c=tint;
                if(desvanecer) c.a *= 1f-T(.66f,1f,(p*2-Vector2.one).magnitude);
                colores[i]=c;
            }
            Enviar(capa,orden,tint.a>0.002f);
        }

        public void Tender(Vector3 raiz,Vector3 punta,float grosor,float arcedura,Color tint,int capa,int orden)
        {
            Vector3 d=punta-raiz;
            Vector3 n=new Vector3(d.y,-d.x,0).normalized;
            if(n.y<0) n=-n;
            for (int i=0;i<vertices.Length;++i)
            {
                Vector2 p=uv[i];
                float t=1-p.x;
                float arco=Mathf.Sin(t*Mathf.PI);
                vertices[i]=Vector3.Lerp(raiz,punta,t) + n*(arco*(grosor*.30f+arcedura*.46f) + (p.y-.57f)*grosor);
                colores[i]=tint;
            }
            Enviar(capa,orden,tint.a>0.002f && d.sqrMagnitude>.001f);
        }

        public void Decorar(float fase,float alpha,int capa,int orden)
        {
            for(int i=0;i<vertices.Length;i++)
            {
                Vector2 p=uv[i];
                float f=p.x-.5f;
                float nube=Mathf.Sin(Mathf.PI*p.x) * Mathf.Sin(Mathf.PI*p.y);
                vertices[i]=new Vector3(.07f+f*1.21f,.035f+.031f*Mathf.Sin(p.x*9+fase*1.5f)+p.y*.18f,0);
                colores[i]=(Color32)new Color(.44f,.65f,.62f,nube*.19f*alpha);
            }
            Enviar(capa,orden,alpha>.002f);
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
