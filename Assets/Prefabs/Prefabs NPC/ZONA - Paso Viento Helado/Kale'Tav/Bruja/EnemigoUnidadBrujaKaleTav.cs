using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Data.Common;
using UnityEngine.UI;
using System.Threading.Tasks;

public class EnemigoUnidadBrujaKaleTav : Unidad
{

    public Sprite imagenConCuervo;
    public Sprite imagenSinCuervo;

    private UnidadPoseController poseControllerBruja;
    private Sprite poseIdleOriginal;
    private bool cuervoAusente;

    /// <summary>True mientras el cuervo esta fuera (volando, picando o volviendo).</summary>
    public bool CuervoOcupado => cuervoAusente;

    // Muestra u oculta el cuervo del hombro de la bruja. Se hace por la pose idle para que otras
    // poses/refrescos no lo vuelvan a mostrar mientras el cuervo esta fuera.
    private void PonerCuervoAusente(bool ausente)
    {
        var secuencia=SecuenciaNPC.De(this);
        if(secuencia!=null){secuencia.sinCuervo=ausente; return;}
        if (poseControllerBruja == null)
        {
            poseControllerBruja = GetComponent<UnidadPoseController>();
        }

        if (poseControllerBruja != null && poseIdleOriginal == null)
        {
            poseIdleOriginal = poseControllerBruja.poseIdle;
        }

        Sprite conCuervo = poseIdleOriginal != null ? poseIdleOriginal : imagenConCuervo;
        Sprite nuevo = ausente ? imagenSinCuervo : conCuervo;
        if (nuevo == null)
        {
            return;
        }

        Sprite mostrandoAhora = uImage != null ? uImage.sprite : null;
        bool estabaEnIdle = mostrandoAhora == (ausente ? conCuervo : imagenSinCuervo);

        if (poseControllerBruja != null)
        {
            poseControllerBruja.poseIdle = nuevo;
            poseControllerBruja.RefrescarPoseActual();
        }

        if (uImage != null && estabaEnIdle)
        {
            uImage.sprite = nuevo;
        }
    }

    private Vector3 ObtenerPuntoCuervoBruja()
    {
        if (SecuenciaNPC.De(this)!=null && uImage!=null)
        {
            var rt=uImage.rectTransform;
            var r=rt.rect;
            float escala=SecuenciaNPC.De(this).Escala(r);
            return rt.TransformPoint(new Vector3(r.center.x+30f*escala*SecuenciaNPC.CorreccionX(rt),SecuenciaNPC.De(this).Apoyo(r)+197f*escala,0));
        }
        float cas = GulekGulVfx.TamanoCasilla();
        Vector3 centro = uImage != null ? uImage.transform.position : transform.position;
        return centro + new Vector3(0f, cas * 0.5f, 0f);
    }

    /// <summary>
    /// Secuencia legible del cuervo: rotulo, el cuervo sale del hombro, vuela en arco hasta la cabeza del objetivo,
    /// pica (el efecto se aplica en el primer picotazo) y vuelve. alImpactar se invoca una sola vez.
    /// </summary>
    public async Task AnimarAtaqueCuervoAsync(Unidad objetivo, Func<bool> alImpactar, bool noEsperarRegreso = false, bool cambiarPoseBruja = true)
    {
        if (cuervoAusente || objetivo == null || HP_actual <= 0f)
        {
            return;
        }

        // noEsperarRegreso (ataque activo): la tarea se libera apenas cae el efecto, para entrar en el margen de
        // tiempo del IA (1,9 s); el cuervo termina de volver solo, sin retener el turno.
        TaskCompletionSource<bool> liberar = noEsperarRegreso ? new TaskCompletionSource<bool>() : null;
        Task completo = EjecutarAnimacionCuervoAsync(objetivo, alImpactar, liberar, cambiarPoseBruja);

        if (liberar != null)
        {
            completo.ContinueWith(t =>
            {
                if (t.IsFaulted) { Debug.LogException(t.Exception); }
            }, TaskScheduler.FromCurrentSynchronizationContext());

            await Task.WhenAny(completo, liberar.Task);
        }
        else
        {
            await completo;
        }
    }

    private async Task EjecutarAnimacionCuervoAsync(Unidad objetivo, Func<bool> alImpactar, TaskCompletionSource<bool> liberar, bool cambiarPoseBruja)
    {
        cuervoAusente = true;
        BrujaCuervo cuervo = null;
        bool impactado = false;
        bool hizoDanio = false; // las plumas del impacto solo salen si el ataque saco vida
        float f = DracoHieloVfx.FactorTiempo();
        float cas = GulekGulVfx.TamanoCasilla();

        try
        {
            // 1) Anticipacion: se anuncia la accion y la bruja hace la pose de ataque antes de soltar al cuervo.
            MostrarRotuloHabilidadIA(TRADU.i.Traducir("Ataque de Cuervo"), new Color(0.78f, 0.7f, 1f, 1f));
            // En la reaccion (cambiarPoseBruja = false) la bruja no cambia de pose ni hace la animacion de ataque.
            if (cambiarPoseBruja) { ReproducirAnimacionAtaque(true); }
            var vuelo = cambiarPoseBruja ? SecuenciaNPC.De(this) : null;
        int marca = vuelo?.PrepararContacto("Vuelo", .65f*f) ?? 0;
            await BattleManager.DelayCombateAsync(Mathf.RoundToInt((cambiarPoseBruja ? 650 : 350) * f));
        vuelo?.ResolverContacto(marca, HP_actual > 0f && objetivo != null);

            if (HP_actual <= 0f || objetivo == null)
            {
                return;
            }

            // 2) El cuervo (negro) sale del hombro; la bruja pasa a mostrarse sin cuervo.
            Vector3 hombro = ObtenerPuntoCuervoBruja();
            PonerCuervoAusente(true); // mientras el cuervo esta fuera (no disponible), la bruja se muestra sin cuervo
            BrujaCuervoVfx.Plumas(hombro, 3, 0.7f);
            cuervo = BrujaCuervoVfx.Crear(hombro);

            // 3) Vuelo lento y suave en arco hasta la cabeza del objetivo.
            // El destino es donde esta el atacante AHORA (no donde estaba al golpear): si un atacante melee
            // todavia vuelve a su casilla, el cuervo lo sigue; si ya volvio, va a su casilla.
            Vector3 ultimaCabeza = hombro;
            Func<Vector3> cabezaActual = () =>
            {
                if (objetivo != null)
                {
                    ultimaCabeza = (objetivo.uImage != null ? objetivo.uImage.transform.position : objetivo.transform.position)
                        + new Vector3(0f, cas * 0.45f, 0f);
                }

                return ultimaCabeza;
            };

            await cuervo.VolarAAsync(cabezaActual, 0.85f * f, cas * 0.7f);
            cuervo.Seguir(cabezaActual); // posado sobre el objetivo mientras pica
            Vector3 cabeza = cabezaActual();

            // 4) Dos picotazos suaves; el efecto cae en el primero.
            for (int i = 0; i < 2; i++)
            {
                if (cuervo == null) { break; }

                cabeza = cabezaActual();
                Task picotazo = cuervo.PicarAsync(0.18f * f);
                await BattleManager.DelayCombateAsync(Mathf.RoundToInt(90 * f)); // el pico toca a mitad del cabeceo

                if (!impactado)
                {
                    impactado = true;
                    BrujaCuervoVfx.SonidoCuervo(cabeza); // el graznido de siempre (antes lo reproducia el VFX del enemigo)
                    if (objetivo != null && objetivo.HP_actual > 0f && alImpactar != null)
                    {
                        hizoDanio = alImpactar();
                    }

                    if (hizoDanio)
                    {
                        BrujaCuervoVfx.Plumas(cabeza, 3, 0.7f);
                    }
                }
                else if (hizoDanio)
                {
                    BrujaCuervoVfx.Plumas(cabeza, 2, 0.6f);
                }

                await picotazo;
                await BattleManager.DelayCombateAsync(Mathf.RoundToInt(70 * f));

                // En el ataque activo, el turno se libera tras el primer picotazo.
                if (i == 0) { liberar?.TrySetResult(true); }
            }

            // 5) Regresa despacio al hombro y la bruja vuelve a mostrar el cuervo.
            if (cuervo != null)
            {
                cuervo.Seguir(null);
                await cuervo.VolarAAsync(ObtenerPuntoCuervoBruja(), 0.75f * f, cas * 0.45f);
                BrujaCuervoVfx.Plumas(ObtenerPuntoCuervoBruja(), 2, 0.5f);
            }
        }
        finally
        {
            if (cuervo != null) { cuervo.Quitar(); }
            if (this != null) { PonerCuervoAusente(false); }
            cuervoAusente = false;
            liberar?.TrySetResult(true);
        }
    }

}
