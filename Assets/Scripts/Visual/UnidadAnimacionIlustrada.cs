using UnityEngine;
using UnityEngine.UI;

// Solo modifica los vertices y el sprite de la ilustracion: no mueve la unidad,
// los puntos de impacto, el Animator, ni los indicadores del tutorial.
[DisallowMultipleComponent]
public sealed class UnidadAnimacionIlustrada : BaseMeshEffect
{
    private static PerfilAnimacionIlustrada[] perfiles;
    private UnidadPoseController controlador;
    private Unidad unidad;
    private Image imagen;
    private PerfilAnimacionIlustrada perfil;
    internal PerfilAnimacionIlustrada PerfilActivo => Disponible ? perfil : null;
    private UnidadPoseController.TipoPoseActual pose;
    private Sprite origen;
    private Sprite ultimoFrame;
    private float tiempo;
    private float? impactoHabilidad;
    private Sprite impactoAlternativo;
    private bool corteHorizontal;
    private float tiempoRespiracion;
    private float faseReposo;
    private float recuperacionDash;
    private bool aplicando;
    private bool detenido;
    private bool esIA;
    private GestoSalvacion salvacion;

    internal void SalvacionExitosa(int tipo)
    {
        if (esIA || !Disponible || !aplicando || !isActiveAndEnabled || unidad == null ||
            unidad.HP_actual <= 0 || unidad.estado_congelado > 0 || unidad.estado_aturdido > 0) return;
        if (duelista == null && caballero == null && purificadora == null && explorador == null &&
            acechador == null && alabardero == null && canalizador == null) return;

        salvacion ??= new GestoSalvacion(perfil.name.EndsWith("2", System.StringComparison.Ordinal));
        salvacion.Iniciar(tipo);
    }

    private Animator animatorOriginal;
    private float progresoAnimator;
    private float proximaMallaReposo;
    private Vector3 desplazamientoPose;
    private object puestaEnEscenaAsesinar;
    private BattleManager batallaPuestaEnEscena;
    private Vector3 origenPuestaEnEscena, destinoPuestaEnEscena;
    private float escalaPuestaEnEscena, tiempoPuestaEnEscena;
    private bool regresoPuestaEnEscena;
    private float ventanaDesaparicionAsesinar, frentePuestaEnEscena;

    internal void IniciarPuestaEnEscenaAsesinar(object token, Vector3 origen, Vector3 destino, float escala,
        float frenteDestino, float preImpacto, BattleManager batalla)
    {
        puestaEnEscenaAsesinar = token;
        batallaPuestaEnEscena = batalla;
        origenPuestaEnEscena = origen;
        destinoPuestaEnEscena = destino;
        escalaPuestaEnEscena = Mathf.Clamp(escala, 0.75f, 1.25f);
        tiempoPuestaEnEscena = 0f;
        regresoPuestaEnEscena = false;
        frentePuestaEnEscena = frenteDestino;
        ventanaDesaparicionAsesinar = Mathf.Min(0.18f, preImpacto * 0.85f);
        if (graphic != null) graphic.SetVerticesDirty();
    }

    internal void IniciarRegresoAsesinar(object token)
    {
        if (puestaEnEscenaAsesinar == null || !ReferenceEquals(puestaEnEscenaAsesinar, token)) return;
        regresoPuestaEnEscena = true;
        tiempoPuestaEnEscena = 0f;
    }

    internal void CerrarPuestaEnEscenaAsesinar(object token)
    {
        if (puestaEnEscenaAsesinar == null || !ReferenceEquals(puestaEnEscenaAsesinar, token)) return;
        puestaEnEscenaAsesinar = null;
        batallaPuestaEnEscena = null;
        if (graphic != null) graphic.SetVerticesDirty();
    }

    private void AvanzarPuestaEnEscenaAsesinar()
    {
        if (puestaEnEscenaAsesinar == null) return;
        if (!unidad || unidad.HP_actual <= 0f || unidad.TurnoInterrumpidoPorDerribo ||
            !batallaPuestaEnEscena || batallaPuestaEnEscena != BattleManager.Instance)
        {
            CerrarPuestaEnEscenaAsesinar(puestaEnEscenaAsesinar);
            return;
        }
        if (batallaPuestaEnEscena.PausaCombateActiva) return;
        tiempoPuestaEnEscena += Time.unscaledDeltaTime;
        if (regresoPuestaEnEscena && tiempoPuestaEnEscena >= 0.22f)
            CerrarPuestaEnEscenaAsesinar(puestaEnEscenaAsesinar);
        else if (graphic != null)
            graphic.SetVerticesDirty();
    }

    private void AplicarPuestaEnEscenaAsesinar(VertexHelper vh)
    {
        if (puestaEnEscenaAsesinar == null || acechador == null) return;
        float t = tiempoPuestaEnEscena;
        float etapa = t / Mathf.Max(0.01f, ventanaDesaparicionAsesinar);
        bool alBlanco = regresoPuestaEnEscena ? t < 0.16f : etapa >= 0.50f;
        float alpha = regresoPuestaEnEscena
            ? (alBlanco ? 1f - Mathf.InverseLerp(0.10f, 0.16f, t) : Mathf.InverseLerp(0.16f, 0.22f, t))
            : (alBlanco ? Mathf.InverseLerp(0.64f, 1f, etapa) : 1f - Mathf.InverseLerp(0f, 0.29f, etapa));
        Vector3 offset = alBlanco ? transform.InverseTransformVector(destinoPuestaEnEscena-origenPuestaEnEscena) : Vector3.zero;
        Vector3 pivote = transform.InverseTransformPoint(origenPuestaEnEscena);
        float escala = alBlanco ? escalaPuestaEnEscena : 1f;
        // Los dos rigs apunalan hacia -X local. La vista puede reflejar el arte antes
        // de dibujarlo; usamos su eje mundial, no el frente logico de la casilla del actor.
        bool invertir = alBlanco && transform.TransformVector(Vector3.left).x * frentePuestaEnEscena < 0f;
        var vertice = new UIVertex();
        for (int i=0;i<vh.currentVertCount;i++)
        {
            vh.PopulateUIVertex(ref vertice, i);
            Vector3 relativo = vertice.position - pivote;
            if (invertir)
            {
                // Reflejar solo la malla visible. No mover el rect, collider, pose ni la casilla.
                Vector3 mundo = transform.TransformVector(relativo);
                mundo.x = -mundo.x;
                relativo = transform.InverseTransformVector(mundo);
            }
            vertice.position = pivote + relativo*escala + offset;
            var color = vertice.color;
            color.a = (byte)Mathf.RoundToInt(color.a*alpha);
            vertice.color = color;
            vh.SetUIVertex(vertice, i);
        }
    }

    internal SecuenciaPurificadora purificadora { get; private set; }
    private SecuenciaDuelista duelista;
    internal SecuenciaNPC npc { get; private set; }
    internal SecuenciaCanalizador canalizador { get; private set; }
    private SecuenciaAcechador acechador;
    private EstelaCortaEmboscada estelaEmboscada;
    internal bool EsImpactoVfxEmboscada(Habilidad fuente) => Disponible && acechador != null &&
        acechador.EsImpactoVfxEmboscada(fuente);
    internal bool EsImpactoVfxEspadaBasica(Habilidad fuente) => Disponible && acechador != null &&
        acechador.EsImpactoVfxEspadaBasica(fuente);
    internal bool UsaSecuenciaAcechador => acechador != null;
    internal void AccionAcechador(SecuenciaAcechador.Clip clip, bool esperar=false, Habilidad fuente=null)
    {
        if (acechador == null || !Disponible) return;
        estelaEmboscada = null; // Una accion nueva no puede unir su trazo al de la anterior.
        acechador.Lanzar(clip, esperar, fuente);
        aplicando = true;
        AplicarFrame();
        graphic.SetVerticesDirty();
    }

    internal void ReaccionAcechador(bool esquiva) => acechador?.Reaccion(esquiva);
    internal void EsquivaCanalizador() { if (Disponible) canalizador?.Esquivar(); }
    private SecuenciaAlabardero alabardero;
    internal bool UsaSecuenciaAlabardero => alabardero != null;
    internal void AccionAlabardero(SecuenciaAlabardero.Clip clip, bool esperar=false)
    {
        if (alabardero == null || !Disponible) return;
        alabardero.Lanzar(clip, esperar);
        aplicando = true;
        AplicarFrame();
        graphic.SetVerticesDirty();
    }

    internal void ReaccionAlabardero(bool esquiva) => alabardero?.Reaccion(esquiva);
    private SecuenciaCaballero caballero;
    internal SecuenciaExplorador explorador { get; private set; }
    internal bool UsaSecuenciaCaballero => caballero != null;
    internal void AccionCaballero(SecuenciaCaballero.Clip clip, bool esperar=false, Habilidad fuente=null)
    {
        if (caballero == null || !Disponible) return;
        caballero.Lanzar(clip, esperar, fuente);
        aplicando = true;
        AplicarFrame();
        graphic.SetVerticesDirty();
    }

    internal void ReaccionCaballero(bool esquiva) => caballero?.Reaccion(esquiva);
    internal bool UsaSecuenciaDuelista => duelista != null && duelista.Mostrando;

    internal void AccionDuelista(string nombre, float duracion, bool esperar = false)
    {
        if (duelista == null || !Disponible) return;
        desplazamientoPose = Vector3.zero;
        duelista.Lanzar(nombre, duracion, esperar);
        aplicando = true;
        AplicarFrame();
        graphic.SetVerticesDirty();
    }

    internal void AvanceDuelista(string clip, float progreso)
    {
        if (duelista == null || !Disponible) return;
        duelista.Recorrido(clip, progreso);
        AplicarFrame();
        graphic.SetVerticesDirty();
    }

    protected override void OnDestroy()
    {
        duelista?.Liberar();
        canalizador?.Liberar();
        acechador?.Liberar();
        alabardero?.Liberar();
        caballero?.Liberar();
        explorador?.Liberar();
        purificadora?.Liberar();
        npc?.Liberar();
        base.OnDestroy();
    }

    public bool UsaSpritesOriginalesIA => esIA && perfil == null;
    public bool Disponible => !detenido && (!esIA || (unidad != null && (!unidad.esInmobil || npc!=null)))
        && (perfil != null ? (alabardero != null || perfil.Coincide(controlador)) : esIA);
    public Sprite PosePreparacion => Disponible && perfil != null ? perfil.preparacion : null;
    internal Sprite PosePasadaEstocada => Disponible && perfil != null ? perfil.pasadaEstocada : null;

    internal Vector3 PuntaPasadaEstocada(bool contacto = false)
    {
        Rect rect = graphic.rectTransform.rect;
        if (UsaSecuenciaDuelista)
            return transform.TransformPoint((Vector3)duelista.Punta(rect, contacto) + desplazamientoPose);
        Vector2 punta = rect.min + Vector2.Scale(rect.size, perfil.puntaPasadaEstocada);
        float apoyoX = rect.xMin + rect.width * perfil.apoyo.x;
        punta.x = apoyoX + (punta.x - apoyoX) * perfil.escalaHorizontal
            + rect.width * perfil.desplazamientoHorizontal;
        return transform.TransformPoint((Vector3)punta + desplazamientoPose);
    }
    public Sprite PoseSiguesTu => Disponible && perfil != null ? perfil.poseSiguesTu : null;

    public static UnidadAnimacionIlustrada IntentarCrear(UnidadPoseController destino)
    {
        if (destino.targetImage == null) return null;
        if (perfiles == null)
            perfiles = Resources.LoadAll<PerfilAnimacionIlustrada>("AnimacionesIlustradas");

        PerfilAnimacionIlustrada elegido = null;
        foreach (PerfilAnimacionIlustrada candidato in perfiles)
        {
            if (!candidato.EstaCompleto || !candidato.Coincide(destino)) continue;
            elegido = candidato;
            break;
        }
        Unidad unidadDestino = destino.GetComponent<Unidad>();
        bool ia = destino.GetComponent<IAUnidad>() != null;
        if (ia && (unidadDestino == null || (unidadDestino.esInmobil && SecuenciaNPC.Identificador(unidadDestino)==null))) return null;
        if (elegido == null && (!ia || unidadDestino == null)) return null;
        UnidadAnimacionIlustrada motor = CrearMotor(unidadDestino, destino.targetImage, ia);
        motor.controlador = destino;
        if (ia && motor.npc == null) motor.npc = SecuenciaNPC.Crear(unidadDestino,destino);
        if (motor.npc != null && !motor.aplicando)
            motor.Reproducir(UnidadPoseController.TipoPoseActual.Idle, destino.targetImage.sprite, true);
        if (motor.perfil != elegido) motor.salvacion = null;
        if (motor.perfil != elegido || (motor.canalizador == null && unidadDestino is ClaseCanalizador))
        {
            motor.canalizador?.Liberar();
            motor.canalizador = unidadDestino is ClaseCanalizador ? SecuenciaCanalizador.Crear(destino,elegido) : null;
        }
        if (motor.perfil != elegido || (motor.purificadora == null && unidadDestino is ClasePurificadora))
        {
            motor.purificadora?.Liberar();
            motor.purificadora = unidadDestino is ClasePurificadora ? SecuenciaPurificadora.Crear(destino,elegido) : null;
        }
        if (motor.perfil != elegido || motor.duelista == null)
        {
            motor.duelista?.Liberar();
            motor.duelista = SecuenciaDuelista.Crear(destino, elegido, unidadDestino as ClaseDuelista);
        }
        if (motor.perfil != elegido || (motor.acechador == null && unidadDestino is ClaseAcechador))
        {
            motor.acechador?.Liberar();
            motor.acechador = unidadDestino is ClaseAcechador ? SecuenciaAcechador.Crear(destino, elegido) : null;
        }
        if (motor.perfil != elegido || (motor.alabardero == null && unidadDestino is ClaseAlabardero))
        {
            motor.alabardero?.Liberar();
            motor.alabardero = unidadDestino is ClaseAlabardero ? SecuenciaAlabardero.Crear(destino, elegido) : null;
        }
        if (motor.perfil != elegido || (motor.caballero == null && unidadDestino is ClaseCaballero))
        {
            motor.caballero?.Liberar();
            motor.caballero = unidadDestino is ClaseCaballero ? SecuenciaCaballero.Crear(destino, elegido) : null;
        }
        if (motor.perfil != elegido || (motor.explorador == null && unidadDestino is ClaseExplorador))
        {
            motor.explorador?.Liberar();
            motor.explorador = unidadDestino is ClaseExplorador ? SecuenciaExplorador.Crear(destino,elegido) : null;
        }
        motor.perfil = elegido;
        motor.faseReposo = Mathf.Abs(destino.GetInstanceID() % 997) * 0.017f;
        return motor;
    }

    private static UnidadAnimacionIlustrada CrearMotor(Unidad destino, Image imagenDestino, bool ia)
    {
        UnidadAnimacionIlustrada motor = imagenDestino.GetComponent<UnidadAnimacionIlustrada>();
        if (motor == null) motor = imagenDestino.gameObject.AddComponent<UnidadAnimacionIlustrada>();
        motor.unidad = destino;
        motor.imagen = imagenDestino;
        motor.esIA = ia;
        // No consume Random del combate (iniciativa, ataques o tutorial).
        motor.faseReposo = Mathf.Abs(imagenDestino.GetInstanceID() % 997) * 0.017f;
        return motor;
    }

    public static void InicializarIASinControlador(Unidad destino)
    {
        if (destino == null || destino.esInmobil || destino.uImage == null || destino.GetComponent<IAUnidad>() == null
            || destino.GetComponent<UnidadPoseController>() != null) return;
        // Los prefabs antiguos conservan su Animator y todos sus sprites.
        UnidadAnimacionIlustrada motor = CrearMotor(destino, destino.uImage, true);
        motor.animatorOriginal = destino.GetComponent<Animator>();
        motor.Reproducir(UnidadPoseController.TipoPoseActual.Idle, destino.uImage.sprite, true);
    }

    public void Reproducir(UnidadPoseController.TipoPoseActual nuevaPose, Sprite spriteOrigen, bool reiniciar)
    {
        if (purificadora != null && purificadora.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            purificadora.Reiniciar();
        }
        if (duelista != null && duelista.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            duelista.Reiniciar();
        }
        if (acechador != null && acechador.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            acechador.Reiniciar();
        }
        if (alabardero != null && alabardero.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            alabardero.Reiniciar();
        }
        if (caballero != null && caballero.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            caballero.Reiniciar();
        }
        if (canalizador != null && canalizador.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            canalizador.Reiniciar();
        }
        if (explorador != null && explorador.Muriendo)
        {
            if (unidad.HP_actual <= 0f) { AplicarFrame(); return; }
            explorador.rig.Iniciar(RigExplorador.Gesto.Reposo);
        }
        bool cambio = nuevaPose != pose || origen != spriteOrigen;
        if (pose == UnidadPoseController.TipoPoseActual.Mover && nuevaPose == UnidadPoseController.TipoPoseActual.Idle)
            recuperacionDash = 0.18f;
        else if (nuevaPose != UnidadPoseController.TipoPoseActual.Idle)
            recuperacionDash = 0f;
        pose = nuevaPose;
        origen = spriteOrigen;
        aplicando = Disponible;
        if (cambio || reiniciar)
        {
            purificadora?.Cambiar(pose, origen);
            duelista?.Cambiar(pose, origen);
            canalizador?.PoseNueva(pose);
            acechador?.Cambiar(pose);
            alabardero?.Cambiar(pose);
            caballero?.Cambiar(pose);
            tiempo = 0f;
            impactoHabilidad = null;
            impactoAlternativo = null;
            corteHorizontal = false;
        }
        if (aplicando) AplicarFrame();
        else ultimoFrame = null;
        if (graphic != null) graphic.SetVerticesDirty();
    }

    internal void DesplazarPose(Vector3 desplazamientoMundo)
    {
        desplazamientoPose = transform.InverseTransformVector(desplazamientoMundo);
        if (graphic != null) graphic.SetVerticesDirty();
    }

    public void Detener()
    {
        salvacion = null;
        if(npc != null && unidad != null && unidad.HP_actual <= 0f)
        {
            desplazamientoPose = Vector3.zero;
            npc.Lanzar("Caida");
            aplicando=true;
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        desplazamientoPose = Vector3.zero;
        if (purificadora != null && unidad != null && unidad.HP_actual <= 0f)
        {
            purificadora.Caer();
            aplicando = true;
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (duelista != null && unidad != null && unidad.HP_actual <= 0f)
        {
            AccionDuelista("Caida", .83f);
            return;
        }
        if (acechador != null && unidad != null && unidad.HP_actual <= 0f)
        {
            AccionAcechador(SecuenciaAcechador.Clip.Caida);
            return;
        }
        if (alabardero != null && unidad != null && unidad.HP_actual <= 0f)
        {
            AccionAlabardero(SecuenciaAlabardero.Clip.Caida);
            return;
        }
        if (caballero != null && unidad != null && unidad.HP_actual <= 0f)
        {
            AccionCaballero(SecuenciaCaballero.Clip.Caida);
            return;
        }
        if (canalizador != null && unidad != null && unidad.HP_actual <= 0f)
        {
            canalizador.Caer();
            aplicando = true;
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (explorador != null && unidad != null && unidad.HP_actual <= 0f)
        {
            if (!explorador.Muriendo) explorador.rig.Iniciar(RigExplorador.Gesto.Caida);
            aplicando=true;
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        detenido = true;
        aplicando = false;
        if (graphic != null) graphic.SetVerticesDirty();
    }

    public void EsperarImpactoHabilidad(bool usarCorteHorizontal = false, Sprite spriteImpactoAlternativo = null)
    {
        if (!Disponible || pose != UnidadPoseController.TipoPoseActual.Atacar) return;
        if (usarCorteHorizontal && (perfil == null || perfil.anticipacionCorteHorizontal == null
            || perfil.impactoCorteHorizontal == null)) return;

        corteHorizontal = usarCorteHorizontal;
        impactoAlternativo = spriteImpactoAlternativo;
        impactoHabilidad = float.PositiveInfinity;
        if (corteHorizontal) AplicarFrame();
    }

    public void ConfirmarImpactoHabilidad()
    {
        if (canalizador != null && Disponible)
        {
            canalizador.Impactar();
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (purificadora != null && Disponible)
        {
            purificadora.Impactar();
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (acechador != null && Disponible)
        {
            acechador.Impactar();
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (alabardero != null && Disponible)
        {
            alabardero.Impactar();
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (caballero != null && Disponible)
        {
            caballero.Impactar();
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (duelista != null && Disponible)
        {
            duelista.Impactar();
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (!Disponible || pose != UnidadPoseController.TipoPoseActual.Atacar || !impactoHabilidad.HasValue) return;
        impactoHabilidad = tiempo;
        AplicarFrame();
        if (graphic != null) graphic.SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        detenido = false;
        npc?.Reiniciar();
        if (npc != null && imagen != null) Reproducir(UnidadPoseController.TipoPoseActual.Idle, imagen.sprite, true);
        purificadora?.Reiniciar();
        duelista?.Reiniciar();
        canalizador?.Reiniciar();
        acechador?.Reiniciar();
        alabardero?.Reiniciar();
        caballero?.Reiniciar();
        explorador?.rig.Iniciar(RigExplorador.Gesto.Reposo);
        tiempo = 0f;
        impactoHabilidad = null;
        impactoAlternativo = null;
        corteHorizontal = false;
        tiempoRespiracion = 0f;
        recuperacionDash = 0f;
    }

    protected override void OnDisable()
    {
        CerrarPuestaEnEscenaAsesinar(puestaEnEscenaAsesinar);
        salvacion = null;
        if (aplicando && imagen != null && imagen.sprite == ultimoFrame && origen != null)
            imagen.sprite = origen;
        aplicando = false;
        base.OnDisable();
    }

    private void Update()
    {
        AvanzarPuestaEnEscenaAsesinar();
        if (UsaSpritesOriginalesIA && controlador == null && Disponible && imagen != null)
            SincronizarAnimatorOriginal();
        if (UsaSpritesOriginalesIA && !Disponible && aplicando)
        {
            aplicando = false;
            if (graphic != null) graphic.SetVerticesDirty();
        }
        if (salvacion != null && BattleManager.Instance != null && BattleManager.Instance.unidadActiva == unidad)
        {
            salvacion = null;
            graphic.SetVerticesDirty();
        }
        if (!aplicando || !Disponible || imagen == null || !imagen.isActiveAndEnabled) return;
        if(npc != null)
        {
            if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
            npc.Paso(Time.deltaTime, Time.unscaledDeltaTime);
            AplicarFrame();
            return;
        }
        // Incluye las poses de perfil del Canalizador en la pausa de combate.
        if ((!esIA || duelista != null || acechador != null || alabardero != null || caballero != null || explorador != null || purificadora != null)
            && BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
        if (duelista != null)
        {
            if (duelista.Muriendo)
            {
                duelista.Paso(Time.deltaTime);
                AplicarFrame();
                return;
            }
        }
        if (acechador != null)
        {
            if (acechador.Muriendo)
            {
                acechador.Paso(Time.deltaTime,0f);
                AplicarFrame();
                graphic.SetVerticesDirty();
                return;
            }
        }
        if (alabardero != null)
        {
            if (alabardero.Muriendo)
            {
                alabardero.Paso(Time.deltaTime,0f);
                AplicarFrame();
                graphic.SetVerticesDirty();
                return;
            }
        }
        if (caballero != null)
        {
            if (caballero.Muriendo)
            {
                caballero.Paso(Time.deltaTime,0f);
                AplicarFrame();
                graphic.SetVerticesDirty();
                return;
            }
        }
        if (explorador != null)
        {
            if (explorador.Muriendo)
            {
                explorador.Paso(Time.deltaTime,pose,0);
                AplicarFrame();
                graphic.SetVerticesDirty();
                return;
            }
        }
        if (canalizador != null && canalizador.Muriendo)
        {
            canalizador.Paso(Time.deltaTime,0f,pose);
            AplicarFrame();
            graphic.SetVerticesDirty();
            return;
        }
        if (purificadora != null)
        {
            if (purificadora.Muriendo)
            {
                purificadora.Paso(Time.deltaTime,0);
                AplicarFrame();
                graphic.SetVerticesDirty();
                return;
            }
        }
        // Respeta una sustitucion externa de sprite y los estados que inmovilizan.
        if (imagen.sprite != ultimoFrame) { salvacion = null; aplicando = false; graphic.SetVerticesDirty(); return; }
        if (unidad != null && (unidad.HP_actual <= 0f || unidad.estado_congelado > 0 || unidad.estado_aturdido > 0)) return;
        if (Time.deltaTime <= 0f) return;
        if (salvacion != null && salvacion.Activa) salvacion.Paso(Time.deltaTime);
        tiempo += Time.deltaTime;
        duelista?.Paso(Time.deltaTime);
        // Reloj independiente: cambiar de turno no salta de fase ni demora ataques.
        float respiracion = UnidadAmbientMotionFx.ObtenerFactorRespiracion(unidad);
        tiempoRespiracion += Time.deltaTime * respiracion;
        canalizador?.Paso(Time.deltaTime, respiracion, pose);
        acechador?.Paso(Time.deltaTime, respiracion);
        alabardero?.Paso(Time.deltaTime, respiracion);
        caballero?.Paso(Time.deltaTime, respiracion);
        purificadora?.Paso(Time.deltaTime,respiracion);
        explorador?.Paso(Time.deltaTime,pose,respiracion);
        recuperacionDash = Mathf.Max(0f, recuperacionDash - Time.deltaTime);
        AplicarFrame();
        if (acechador != null && acechador.PuntaEstelaEmboscada(graphic.rectTransform.rect, desplazamientoPose, out Vector3 punta))
        {
            if (estelaEmboscada == null) estelaEmboscada = EstelaCortaEmboscada.Crear();
            estelaEmboscada.Agregar(transform.TransformPoint(punta));
        }
        // En calidad Baja la respiración en reposo rearma la malla a 30 por segundo. Ataques y golpes, siempre.
        if (pose == UnidadPoseController.TipoPoseActual.Idle && GraphicsQuality.IsLow)
        {
            if (Time.unscaledTime < proximaMallaReposo) return;
            proximaMallaReposo = Time.unscaledTime + 1f / 31f;
        }
        graphic.SetVerticesDirty();
    }

    internal void RefrescarContactoNPC()
    {
        if (npc != null && aplicando && imagen != null && imagen.isActiveAndEnabled) AplicarFrame();
    }

    private void AplicarFrame()
    {
        if(npc != null)
        {
            ultimoFrame=npc.Evaluar(pose,origen);
            if(imagen.sprite!=ultimoFrame) imagen.sprite=ultimoFrame;
            else if(npc.RedibujarMallaEspectral) graphic.SetVerticesDirty();
            return;
        }
        if (UsaSpritesOriginalesIA) { ultimoFrame = imagen.sprite; return; }
        ultimoFrame = canalizador?.Evaluar(pose) ?? purificadora?.sprite ?? explorador?.sprite ?? acechador?.Evaluar(pose, origen) ?? alabardero?.Evaluar(pose, origen) ?? caballero?.Evaluar(pose, origen) ?? duelista?.Evaluar(pose, origen, tiempo) ?? EvaluarFrame(perfil, pose, tiempo, controlador, origen, impactoHabilidad, corteHorizontal, impactoAlternativo);
        if (imagen.sprite != ultimoFrame) imagen.sprite = ultimoFrame;
    }

    private void SincronizarAnimatorOriginal()
    {
        UnidadPoseController.TipoPoseActual actual = UnidadPoseController.TipoPoseActual.Idle;
        bool reiniciar = false;
        if (animatorOriginal != null && animatorOriginal.isActiveAndEnabled
            && animatorOriginal.runtimeAnimatorController != null)
        {
            AnimatorStateInfo estado = animatorOriginal.GetCurrentAnimatorStateInfo(0);
            if (estado.IsName("Animacion_Ataque"))
            {
                actual = UnidadPoseController.TipoPoseActual.Atacar;
                reiniciar = estado.normalizedTime < progresoAnimator;
            }
            else if (!estado.IsName("Animacion_idle") && !estado.IsName("New State")
                && !estado.IsName("Animacion_TurnoNuevo"))
                actual = UnidadPoseController.TipoPoseActual.Habilidad;
            progresoAnimator = estado.normalizedTime;
        }
        if (unidad.movimientoEnCurso) actual = UnidadPoseController.TipoPoseActual.Mover;
        Reproducir(actual, imagen.sprite, reiniciar);
    }

    public static Sprite EvaluarFrame(PerfilAnimacionIlustrada datos, UnidadPoseController.TipoPoseActual estado,
        float segundos, UnidadPoseController destino, Sprite spriteOrigen = null, float? impactoHabilidad = null,
        bool corteHorizontal = false, Sprite impactoAlternativo = null)
    {
        switch (estado)
        {
            case UnidadPoseController.TipoPoseActual.Mover:
                if (datos.dash != null) return datos.dash;
                return destino.poseMover != null ? destino.poseMover : datos.origenMover;
            case UnidadPoseController.TipoPoseActual.Atacar:
                // Usa el mismo instante de impacto que las habilidades existentes.
                float impactoSeg = impactoHabilidad ?? MeleeTimingUtility.CalcularPreImpactoMs(destino) / 1000f;
                if (segundos < impactoSeg)
                    return corteHorizontal && datos.anticipacionCorteHorizontal != null ? datos.anticipacionCorteHorizontal : datos.anticipacion;
                if (segundos < impactoSeg + 0.18f)
                    return impactoAlternativo ?? (corteHorizontal && datos.impactoCorteHorizontal != null ? datos.impactoCorteHorizontal : datos.impacto);
                return ResolverReposo(datos, destino);
            case UnidadPoseController.TipoPoseActual.Habilidad:
                if (datos.soporte != null && (spriteOrigen == null || spriteOrigen == destino.poseHabilidad))
                    return datos.soporte;
                return spriteOrigen != null ? spriteOrigen : destino.poseHabilidad;
            default:
                Sprite reposoActual = spriteOrigen != null ? spriteOrigen : destino.ObtenerPoseReposoActual();
                return reposoActual == datos.origenIdle ? datos.reposo :
                    datos.atento != null && reposoActual == datos.origenTurnoActivo ? datos.atento : reposoActual;
        }
    }

    private static Sprite ResolverReposo(PerfilAnimacionIlustrada datos, UnidadPoseController destino)
    {
        Sprite reposoActual = destino.ObtenerPoseReposoActual();
        return reposoActual == datos.origenIdle ? datos.reposo :
                    datos.atento != null && reposoActual == datos.origenTurnoActivo ? datos.atento : reposoActual;
    }

    internal Sprite CapturarFantasmaCanalizador(Sprite actual, out System.Collections.Generic.List<UIVertex> malla)
    {
        return canalizador.CapturarFantasma(actual, imagen.rectTransform.rect, desplazamientoPose, out malla);
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || (perfil == null && !esIA) || imagen == null || ultimoFrame == null
            || imagen.sprite != ultimoFrame || vh.currentVertCount == 0) return;
        Rect rect = graphic.rectTransform.rect;
        if(npc != null) { npc.Ajustar(vh,rect,desplazamientoPose); return; }
        int capas = vh.currentVertCount % 6 == 0 ? vh.currentVertCount / 6 : 1;
        AjustarIlustracion(vh, rect);
        AplicarPuestaEnEscenaAsesinar(vh);
        if (salvacion == null || !salvacion.Activa || unidad == null || unidad.HP_actual <= 0) return;
        if (BattleManager.Instance != null && BattleManager.Instance.unidadActiva == unidad) return;

        // La pose lógica puede seguir en Idle durante un impacto o una transición.
        // El párpado sólo tiene un anclaje válido si el rostro ya está en su sitio.
        bool rostroEstable = pose == UnidadPoseController.TipoPoseActual.Idle &&
            (duelista?.RostroEstable ?? caballero?.RostroEstable ?? alabardero?.RostroEstable ??
             explorador?.rig.RostroEstable ?? acechador?.RostroEstable ?? canalizador?.RostroEstable ??
             purificadora?.RostroEstable ?? false);
        salvacion.Aplicar(vh, capas, rect, desplazamientoPose, controlador, perfil, unidad, rostroEstable);
    }

    private void AjustarIlustracion(VertexHelper vh, Rect rect)
    {
        if (canalizador != null && canalizador.Ajustar(vh,rect,desplazamientoPose,ultimoFrame)) return;
        if (purificadora != null) { purificadora.Ajustar(vh,rect,desplazamientoPose); return; }
        if (UsaSecuenciaDuelista)
        {
            duelista.Ajustar(vh, rect, desplazamientoPose);
            return;
        }
        if (acechador != null)
        {
            acechador.Ajustar(vh, rect, desplazamientoPose);
            return;
        }
        if (alabardero != null)
        {
            alabardero.Ajustar(vh, rect, desplazamientoPose);
            return;
        }
        if (caballero != null)
        {
            caballero.Ajustar(vh, rect, desplazamientoPose);
            return;
        }
        if (explorador != null)
        {
            explorador.Ajustar(vh,rect,desplazamientoPose);
            return;
        }
        Vector2 apoyo = rect.min + Vector2.Scale(rect.size, perfil != null ? perfil.apoyo : new Vector2(0.5f, 0f));
        if (UsaSpritesOriginalesIA)
        {
            // Usa la base de la geometria real, incluso con preserveAspect o malla ajustada.
            UIVertex baseVertice = default;
            apoyo.y = float.PositiveInfinity;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref baseVertice, i);
                apoyo.y = Mathf.Min(apoyo.y, baseVertice.position.y);
            }
        }
        bool frameCorteHorizontal = perfil != null && (ultimoFrame == perfil.anticipacionCorteHorizontal
            || ultimoFrame == perfil.impactoCorteHorizontal);
        bool frameNuevo = frameCorteHorizontal || (perfil != null && (ultimoFrame == perfil.reposo || ultimoFrame == perfil.anticipacion
            || ultimoFrame == perfil.impacto || ultimoFrame == perfil.preparacion
            || ultimoFrame == perfil.poseSiguesTu || ultimoFrame == perfil.pasadaEstocada
            || ultimoFrame == perfil.dash || ultimoFrame == perfil.soporte || ultimoFrame == perfil.atento
            || ultimoFrame == impactoAlternativo));
        // Las poses originales ya tienen el encuadre del prefab.
        if (!frameNuevo && perfil != null) apoyo.x += rect.width * perfil.desplazamientoHorizontal;
        float estirar = 0f;
        float inclinar = 0f;
        bool inmovil = !aplicando || !Disponible || (unidad != null
            && (unidad.HP_actual <= 0f || unidad.estado_congelado > 0 || unidad.estado_aturdido > 0));
        if (!inmovil && pose == UnidadPoseController.TipoPoseActual.Idle)
        {
            float onda = Mathf.Sin(tiempoRespiracion * 2.1f + faseReposo);
            estirar = onda * (perfil != null ? perfil.respiracion : 0.006f);
            inclinar = Mathf.Sin(tiempoRespiracion * 1.05f + faseReposo) * 0.0025f;
            inclinar -= 0.025f * Mathf.SmoothStep(0f, 1f, recuperacionDash / 0.18f);
        }
        else if (!inmovil && pose == UnidadPoseController.TipoPoseActual.Mover)
        {
            // Impulso unico y asentamiento: conserva el dash, sin pasos ni rebote ciclico.
            estirar = -0.009f * Mathf.Sin(Mathf.Clamp01(tiempo / 0.24f) * Mathf.PI);
            inclinar = -0.025f * (1f - Mathf.Exp(-tiempo / 0.07f))
                + 0.004f * Mathf.Sin(tiempo * 12f) * Mathf.Exp(-tiempo / 0.28f);
        }
        else if (!inmovil && pose == UnidadPoseController.TipoPoseActual.Atacar)
        {
            float impactoSeg = impactoHabilidad ?? MeleeTimingUtility.CalcularPreImpactoMs(controlador) / 1000f;
            inclinar = tiempo < impactoSeg
                ? 0.014f * Mathf.Sin(Mathf.Clamp01(tiempo / Mathf.Max(0.01f, impactoSeg)) * Mathf.PI * 0.5f)
                : -0.022f * Mathf.Clamp01(1f - (tiempo - impactoSeg) / 0.22f);
        }

        // El barrido usa mas lienzo lateral que los sprites de perfil de 1024 px.
        float anchoRelativo = frameCorteHorizontal ? ultimoFrame.rect.width / 1024f : 1f;
        UIVertex vertice = default;
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref vertice, i);
            float altura = vertice.position.y - apoyo.y;
            if (frameNuevo)
                vertice.position.x = apoyo.x + (vertice.position.x - apoyo.x) * perfil.escalaHorizontal * anchoRelativo
                    + rect.width * perfil.desplazamientoHorizontal;
            vertice.position.y += altura * estirar;
            vertice.position.x += altura * inclinar;
            // El Canalizador conserva sprites de perfil durante el dash y el daño.
            if (canalizador != null)
            {
                float eje = rect.xMin + rect.width * (perfil.apoyo.x + perfil.desplazamientoHorizontal);
                vertice.position.x = eje + (vertice.position.x - eje) * SecuenciaCanalizador.Ancho
                    + rect.width * canalizador.AjusteHorizontal;
                vertice.position.y = apoyo.y + (vertice.position.y - apoyo.y) * SecuenciaCanalizador.Alto
                    + rect.height * canalizador.AjusteApoyo;
            }
            if (!inmovil) vertice.position += desplazamientoPose;
            vh.SetUIVertex(vertice, i);
        }
    }
}
