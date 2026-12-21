using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class AparienciaAlternativaUnidad
{
    public string nombre;
    public Sprite retrato;
    public Sprite poseIdle;
    public Sprite poseMover;
    public Sprite poseAtacar;
    public Sprite poseHabilidad;
    public Sprite poseRecibirDanio;
    public Sprite poseTurnoActivo;

    public bool TieneContenido()
    {
        return retrato != null || poseIdle != null || poseMover != null || poseAtacar != null || poseHabilidad != null || poseRecibirDanio != null || poseTurnoActivo != null;
    }
}

// Controlador generico de poses por sprite para unidades (jugador o IA)
public class UnidadPoseController : MonoBehaviour
{
    public enum TipoPoseActual
    {
        Idle,
        Mover,
        Atacar,
        Habilidad,
        RecibirDanio
    }

    [Header("Destino")]
    public Image targetImage; // Si es null, se usa Unidad.uImage

    [Header("Poses")]
    public Sprite poseIdle;
    public Sprite poseMover;
    public Sprite poseAtacar;
    public Sprite poseHabilidad; // Para habilidades no hostiles
    public Sprite poseRecibirDanio;
    public Sprite poseTurnoActivo;

    [Header("Tiempos Pose Transitoria (seg)")]
    public float duracionPoseAtacar = 1.0f;
    public float duracionPoseDanyo = 0.4f;
    public float duracionPoseHabilidad = 1.0f;

    [Header("Timing Melee Centralizado")]
    [Range(0f, 1f)] public float meleeFraccionImpacto = 0.35f;
    [Min(0f)] public float meleePreImpactoFallback = 0.22f;
    [Min(0f)] public float meleePreImpactoMin = 0.08f;
    [Min(0f)] public float meleePreImpactoMax = 0.42f;
    [Min(0f)] public float meleePostImpacto = 0.16f;
    [Min(0f)] public float meleePostImpactoMin = 0.05f;
    [Min(0f)] public float meleePostImpactoMax = 0.30f;

    Unidad unidad;
    Coroutine revertCoroutine;
    bool mantenerPoseHabilidad = false;
    bool mantenerPoseAtaque = false;
    int contadorObjetivoHostilActivo = 0;
    bool objetivoHostilTemporalActivo = false;
    TipoPoseActual poseActual = TipoPoseActual.Idle;
    Sprite poseIdleBaseConfigurada;
    Sprite poseMoverBaseConfigurada;
    Sprite poseAtacarBaseConfigurada;
    Sprite poseHabilidadBaseConfigurada;
    Sprite poseRecibirDanioBaseConfigurada;
    Sprite poseTurnoActivoBaseConfigurada;
    Coroutine objetivoHostilTemporalCoroutine;
    UnidadAnimacionIlustrada animacionIlustrada;
    Sprite poseHabilidadTemporal;

    public bool TieneAnimacionIlustrada => animacionIlustrada != null && animacionIlustrada.Disponible;

    void Awake()
    {
        unidad = GetComponent<Unidad>();
        if (targetImage == null && unidad != null)
        {
            targetImage = unidad.uImage;
        }

        // Si no se definio una pose idle, usa la sprite actual asignada
        if (poseIdle == null && targetImage != null)
        {
            poseIdle = targetImage.sprite;
        }

        poseIdleBaseConfigurada = poseIdle;
        poseMoverBaseConfigurada = poseMover;
        poseAtacarBaseConfigurada = poseAtacar;
        poseHabilidadBaseConfigurada = poseHabilidad;
        poseRecibirDanioBaseConfigurada = poseRecibirDanio;
        poseTurnoActivoBaseConfigurada = poseTurnoActivo;
        animacionIlustrada = UnidadAnimacionIlustrada.IntentarCrear(this);
    }

    void Start()
    {
        if (animacionIlustrada != null) RefrescarPoseActual();
    }

    public void DetenerAnimacionIlustrada()
    {
        if (animacionIlustrada != null) animacionIlustrada.Detener();
    }

    bool DebeAplicar()
    {
        // Aplica tanto a unidades de jugador como IA mientras haya imagen de destino
        return targetImage != null;
    }

    void SetSprite(Sprite sp, bool reiniciarAnimacion = false)
    {
        // Una IA sin sprite para esta pose conserva la imagen, pero cambia el estado del movimiento.
        if (sp == null && targetImage != null && animacionIlustrada != null
            && animacionIlustrada.UsaSpritesOriginalesIA)
            sp = targetImage.sprite;
        if (!DebeAplicar() || sp == null)
        {
            return;
        }

        targetImage.sprite = sp;
        if (animacionIlustrada != null)
            animacionIlustrada.Reproducir(poseActual, sp, reiniciarAnimacion);
    }

    bool EstaUnidadEnTurnoActivo()
    {
        return unidad != null && BattleManager.Instance != null && BattleManager.Instance.unidadActiva == unidad;
    }

    Sprite ResolverPoseIdle()
    {
        if (poseTurnoActivo != null && (EstaUnidadEnTurnoActivo() || contadorObjetivoHostilActivo > 0))
        {
            return poseTurnoActivo;
        }

        return poseIdle;
    }

    public Sprite ObtenerPoseReposoActual()
    {
        return ResolverPoseIdle();
    }

    internal bool EsObjetivoHostil => contadorObjetivoHostilActivo > 0;
    internal bool PuedeMostrarObjetivoHostil => poseTurnoActivo != null ||
        (animacionIlustrada != null && animacionIlustrada.npc != null);

    public void EnterPoseObjetivoHostil()
    {
        contadorObjetivoHostilActivo++;
        RefrescarPoseActual();
    }

    public void ExitPoseObjetivoHostil()
    {
        contadorObjetivoHostilActivo = Mathf.Max(0, contadorObjetivoHostilActivo - 1);
        RefrescarPoseActual();
    }

    public void PlayPoseObjetivoHostilTemporal(float duracion)
    {
        if (!objetivoHostilTemporalActivo)
        {
            objetivoHostilTemporalActivo = true;
            EnterPoseObjetivoHostil();
        }
        else
        {
            RefrescarPoseActual();
        }

        if (objetivoHostilTemporalCoroutine != null)
        {
            StopCoroutine(objetivoHostilTemporalCoroutine);
        }

        objetivoHostilTemporalCoroutine = StartCoroutine(LiberarPoseObjetivoHostilTemporal(duracion));
    }

    IEnumerator LiberarPoseObjetivoHostilTemporal(float duracion)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, duracion));
        objetivoHostilTemporalCoroutine = null;
        if (objetivoHostilTemporalActivo)
        {
            objetivoHostilTemporalActivo = false;
            ExitPoseObjetivoHostil();
        }
    }

    public void SetIdle()
    {
        if (mantenerPoseHabilidad || mantenerPoseAtaque)
        {
            return;
        }

        CancelarReversionAutomatica();
        poseActual = TipoPoseActual.Idle;
        poseHabilidadTemporal = null;
        SetSprite(ResolverPoseIdle());
    }

    public void OnStartMove()
    {
        CancelarReversionAutomatica();
        poseActual = TipoPoseActual.Mover;
        if (unidad is EnemigoUnidadSilenciadorKadryn) SecuenciaNPC.De(unidad)?.IniciarDashCasillaSilenciador();
        SetSprite(poseMover);
    }

    public void OnStopMove()
    {
        if (unidad is EnemigoUnidadSilenciadorKadryn) SecuenciaNPC.De(unidad)?.TerminarDashCasillaSilenciador();
        CancelarReversionAutomatica();
        poseActual = TipoPoseActual.Idle;
        SetSprite(ResolverPoseIdle());
    }

    public void PlayAttackPose()
    {
        if (mantenerPoseHabilidad || mantenerPoseAtaque)
        {
            return; // Mantener pose de habilidad tiene prioridad
        }

        poseActual = TipoPoseActual.Atacar;
        SetSprite(poseAtacar, true);
        IniciarReversion(duracionPoseAtacar);
    }

    public void PlaySkillPose()
    {
        poseHabilidadTemporal = null;
        if (mantenerPoseHabilidad)
        {
            CancelarReversionAutomatica();

            poseActual = TipoPoseActual.Habilidad;
            SetSprite(poseHabilidad);
            return;
        }

        poseActual = TipoPoseActual.Habilidad;
        SetSprite(poseHabilidad);
        IniciarReversion(duracionPoseHabilidad);
    }

    public bool PlayPreparationPose()
    {
        return PlayTemporarySkillPose(animacionIlustrada != null ? animacionIlustrada.PosePreparacion : null);
    }

    public bool PlayThreatenPose()
    {
        return PlayTemporarySkillPose(animacionIlustrada != null ? animacionIlustrada.PoseSiguesTu : null);
    }

    private bool PlayTemporarySkillPose(Sprite pose)
    {
        if (pose == null || mantenerPoseHabilidad || mantenerPoseAtaque || !DebeAplicar()) return false;
        poseHabilidadTemporal = pose;
        poseActual = TipoPoseActual.Habilidad;
        SetSprite(pose);
        IniciarReversion(duracionPoseHabilidad);
        return true;
    }

    public void PlayDamagePose()
    {
        if (poseRecibirDanio == null)
        {
            if (poseTurnoActivo != null)
            {
                PlayPoseObjetivoHostilTemporal(duracionPoseDanyo);
            }
            return;
        }

        CancelarReversionAutomatica();
        poseActual = TipoPoseActual.RecibirDanio;
        SetSprite(poseRecibirDanio);
        IniciarReversion(duracionPoseDanyo);
    }

    // Mantiene la pose de habilidad fija hasta que se libere manualmente
    public void EnterSkillPoseHold(Sprite spriteTemporal = null)
    {
        poseHabilidadTemporal = spriteTemporal;
        mantenerPoseHabilidad = true;
        CancelarReversionAutomatica();

        poseActual = TipoPoseActual.Habilidad;
        SetSprite(poseHabilidadTemporal != null ? poseHabilidadTemporal : poseHabilidad);
    }

    // Sale del modo de pose fija y vuelve a Idle
    public void ExitPoseHold(bool restaurarIdle = true)
    {
        mantenerPoseHabilidad = false;
        CancelarReversionAutomatica();

        if (restaurarIdle)
        {
            SetIdle();
        }
        else
        {
            poseHabilidadTemporal = null;
            poseActual = TipoPoseActual.Idle;
        }
    }

    public void EnterAttackPoseHold()
    {
        mantenerPoseAtaque = true;
        CancelarReversionAutomatica();

        poseActual = TipoPoseActual.Atacar;
        SetSprite(poseAtacar, true);
    }

    public void ExitAttackPoseHold(bool restaurarIdle = true)
    {
        mantenerPoseAtaque = false;
        CancelarReversionAutomatica();

        if (restaurarIdle)
        {
            SetIdle();
        }
    }

    public void ConfigurarPoses(Sprite idle, Sprite mover, Sprite atacar, Sprite habilidad, Sprite recibirDanio = null, Sprite turnoActivo = null, bool refrescarPoseActual = true)
    {
        poseHabilidadTemporal = null;
        poseIdle = idle;
        poseMover = mover;
        poseAtacar = atacar;
        poseHabilidad = habilidad;
        poseRecibirDanio = recibirDanio;
        poseTurnoActivo = turnoActivo;
        animacionIlustrada = UnidadAnimacionIlustrada.IntentarCrear(this);

        if (refrescarPoseActual)
        {
            RefrescarPoseActual();
        }
    }

    public Sprite ObtenerPoseIdleBase()
    {
        return poseIdleBaseConfigurada;
    }

    public Sprite ObtenerPoseMoverBase()
    {
        return poseMoverBaseConfigurada;
    }

    public Sprite ObtenerPoseAtacarBase()
    {
        return poseAtacarBaseConfigurada;
    }

    public Sprite ObtenerPoseHabilidadBase()
    {
        return poseHabilidadBaseConfigurada;
    }

    public Sprite ObtenerPoseRecibirDanioBase()
    {
        return poseRecibirDanioBaseConfigurada;
    }

    public Sprite ObtenerPoseTurnoActivoBase()
    {
        return poseTurnoActivoBaseConfigurada;
    }

    public void RestaurarPosesBase(bool refrescarPoseActual = true)
    {
        poseHabilidadTemporal = null;
        poseIdle = poseIdleBaseConfigurada;
        poseMover = poseMoverBaseConfigurada;
        poseAtacar = poseAtacarBaseConfigurada;
        poseHabilidad = poseHabilidadBaseConfigurada;
        poseRecibirDanio = poseRecibirDanioBaseConfigurada;
        poseTurnoActivo = poseTurnoActivoBaseConfigurada;
        animacionIlustrada = UnidadAnimacionIlustrada.IntentarCrear(this);

        if (refrescarPoseActual)
        {
            RefrescarPoseActual();
        }
    }

    public void RefrescarPoseActual()
    {
        if (mantenerPoseHabilidad)
        {
            poseActual = TipoPoseActual.Habilidad;
        }
        else if (mantenerPoseAtaque)
        {
            poseActual = TipoPoseActual.Atacar;
        }

        switch (poseActual)
        {
            case TipoPoseActual.Mover:
                SetSprite(poseMover != null ? poseMover : ResolverPoseIdle());
                break;
            case TipoPoseActual.Atacar:
                SetSprite(poseAtacar != null ? poseAtacar : ResolverPoseIdle());
                break;
            case TipoPoseActual.Habilidad:
                SetSprite(poseHabilidadTemporal != null ? poseHabilidadTemporal : (poseHabilidad != null ? poseHabilidad : ResolverPoseIdle()));
                break;
            case TipoPoseActual.RecibirDanio:
                SetSprite(poseRecibirDanio != null ? poseRecibirDanio : ResolverPoseIdle());
                break;
            default:
                SetSprite(ResolverPoseIdle());
                break;
        }
    }

    void IniciarReversion(float delay)
    {
        if (revertCoroutine != null)
        {
            StopCoroutine(revertCoroutine);
        }

        revertCoroutine = StartCoroutine(RevertirTras(delay));
    }

    void CancelarReversionAutomatica()
    {
        if (revertCoroutine != null)
        {
            StopCoroutine(revertCoroutine);
            revertCoroutine = null;
        }
    }

    IEnumerator RevertirTras(float seg)
    {
        yield return new WaitForSeconds(seg);
        SetIdle();
        revertCoroutine = null;
    }
}
