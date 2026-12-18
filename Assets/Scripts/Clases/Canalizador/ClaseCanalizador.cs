using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Unity.VisualScripting;
using System.Data.Common;

public class ClaseCanalizador : Unidad
{
    public List<AparienciaAlternativaUnidad> aparienciasAlternativas = new List<AparienciaAlternativaUnidad>();

    [SerializeField] private int TierEnergia = 0;
    public int PASIVA_AcumulacionProtegida; //0 no tiene, 1 nv 1, 2 nv 2, 3nv 3,       4 nv 4a ? 5 nv 4b
    public int PASIVA_ExcesoDePoder; //0 no tiene, 1 nv 1, 2 nv 2, 3nv 3,       4 nv 4a ? 5 nv 4b

    public override void AplicarAparienciaAlternativaAleatoria()
    {
        AplicarAparienciaAlternativaAleatoriaDesdeLista(aparienciasAlternativas);
    }

    public override void AplicarAparienciaAlternativaPorIndice(int indiceApariencia)
    {
        AplicarAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia);
    }

    public override int ObtenerCantidadAparienciasAlternativas()
    {
        return ObtenerCantidadAparienciasAlternativasDesdeLista(aparienciasAlternativas);
    }

    public override bool EsIndiceAparienciaAlternativaValido(int indiceApariencia)
    {
        return EsIndiceAparienciaAlternativaValidoDesdeLista(aparienciasAlternativas, indiceApariencia);
    }

    public override Sprite ObtenerRetratoAparienciaAlternativa(int indiceApariencia)
    {
        return ObtenerRetratoAparienciaAlternativaDesdeLista(aparienciasAlternativas, indiceApariencia);
    }

    public override List<int> ObtenerIndicesAparienciasAlternativasDisponibles()
    {
        return ObtenerIndicesAparienciasAlternativasDisponiblesDesdeLista(aparienciasAlternativas);
    }

    public override int ElegirIndiceAparienciaAlternativaAleatoria()
    {
        return ElegirIndiceAparienciaAlternativaAleatoriaDesdeLista(aparienciasAlternativas);
    }


    public async override void RecibirDanio(float danio, int tipoDanio, bool esCritico, Unidad uCausante, int delayefectos = 0, bool ignorarEscudo = false)
    {
        base.RecibirDanio(danio, tipoDanio, esCritico, uCausante, delayefectos, ignorarEscudo);


        
        //Remueve reaccion escudo energético al ser dañado si no es NV 4
      if(gameObject != null)
      {
      if(gameObject.GetComponent<ReaccionEscudoEnergetico>() != null)
      {
        ReaccionEscudoEnergetico reacc = gameObject.GetComponent<ReaccionEscudoEnergetico>();
        if(reacc.NIVEL != 4) //Si tiene la reaccion activa y no es nivel 4a, la remueve
        {
          Destroy(reacc);
          await gameObject.GetComponent<Unidad>().GenerarTextoFlotante("<s>" + TRADU.i.Traducir("Escudo Energético") + "</s>", Color.blue);
          

        }

      }
     }
    

    }

    protected override void AlRecibirDanioReal(float danioReal, int tipoDanio, bool esCritico, Unidad uCausante)
    {
        base.AlRecibirDanioReal(danioReal, tipoDanio, esCritico, uCausante);
        ChequearResisteAcumulandoEnergia(danioReal);
    }

    public override void OcasionoDanioaEnemigo(Unidad victima, int tipoDanio, bool esCritico, float danio)
    {
        base.OcasionoDanioaEnemigo(victima, tipoDanio, esCritico, danio);

        if (PASIVA_ExcesoDePoder > 0 && esCritico)
        {
            int dam =UnityEngine.Random.Range(1,5);
            if (PASIVA_ExcesoDePoder > 1) { dam--; }
            if (PASIVA_ExcesoDePoder > 2) { dam--; }

            RecibirDanio(dam, 8, false, this);
            //--Genera Residuo energetico
            List<Casilla> casillasAlrededor = CasillaPosicion.ObtenerCasillasAlrededor(2);
            List<Casilla> casillasDesocupadas = casillasAlrededor.FindAll(c => c.Presente == null);
            if (casillasDesocupadas.Count > 0)
            {
                Casilla casillaAlAzar = casillasDesocupadas[UnityEngine.Random.Range(0, casillasDesocupadas.Count)];
                // Aquí puedes usar casillaAlAzar según lo que necesites hacer
                casillaAlAzar.AddComponent<ResiduoEnergetico>();
                casillaAlAzar.GetComponent<ResiduoEnergetico>().InicializarCreador(this, PASIVA_ExcesoDePoder);
            }

            if (PASIVA_ExcesoDePoder == 4)
            {
                 //--Genera Residuo energetico
                List<Casilla> casillasAlrededor2 = CasillaPosicion.ObtenerCasillasAlrededor(2);
                List<Casilla> casillasDesocupadas2 = casillasAlrededor.FindAll(c => c.Presente == null);
                if (casillasDesocupadas.Count > 0)
                {
                    Casilla casillaAlAzar2 = casillasDesocupadas2[UnityEngine.Random.Range(0, casillasDesocupadas2.Count)];
                    // Aquí puedes usar casillaAlAzar según lo que necesites hacer
                    casillaAlAzar2.AddComponent<ResiduoEnergetico>();
                    casillaAlAzar2.GetComponent<ResiduoEnergetico>().InicializarCreador(this, PASIVA_ExcesoDePoder);
                }

            }

        }
    }

    public override void ComienzoBatallaClase()
    {
        base.ComienzoBatallaClase();



        if (PASIVA_ExcesoDePoder > 0)
        {
            mod_CriticoRangoDado += 1; 
            if (PASIVA_ExcesoDePoder == 5)
            { 
              mod_CriticoRangoDado += 1; 
            }

        }
     


    }

    public override void RemoverBuffNombre(string nombreBuff)
    {
        base.RemoverBuffNombre(nombreBuff);
         // Si el Canalizador pierde "Acumulando", vuelve a la pose normal
        if (nombreBuff == "Acumulando")
        {
        var poseCtrl = GetComponent<UnidadPoseController>();
        if (poseCtrl != null) { poseCtrl.ExitPoseHold(); }
        }
    }
    void ChequearResisteAcumulandoEnergia(float danio)
    {
        if (danio <= 0)
        {
            return;
        }

        if (TieneBuffNombre("Acumulando")) //Si está acumulando, hace TS mental (concentracion) para ver si se interrumpe.
        {

            int DC = (int)(8 + danio / 4);
            if (TiradaSalvacion(3, 10 + danio / 3))
            {
                RemoverBuffNombre("Acumulando");
                string nombreUnidad = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
                BattleManager.Instance.EscribirLog(nombreUnidad + TRADU.i.Traducir(" falló la Tirada de Concentración y ya no acumula energía."));
            }
        }



    }

    public override void ActualizarClaseComienzoTurno()
    {
        if (TieneBuffNombre("Acumulando"))
        {
            int anterior = TierEnergia;
            CambiarEnergia(1);
            RemoverBuffNombre("Acumulando");
            if (TierEnergia > anterior) GetComponent<UnidadCanalizadorAuraFx>()?.CompletarCarga();
        }


    }

    public void CambiarEnergia(int n)
    {
        TierEnergia += n;

        if (TierEnergia < 0) { TierEnergia = 0; }
        if (TierEnergia > 3) { TierEnergia = 3; }

        string nombreUnidad = TRADU.i != null ? TRADU.i.Traducir(uNombre) : uNombre;
        string ahoraManeja = TRADU.i != null ? TRADU.i.Traducir(" ahora Maneja un Nivel ") : " ahora Maneja un Nivel ";
        string deEnergia = TRADU.i != null ? TRADU.i.Traducir(" de Energía.") : " de Energía.";
        BattleManager.Instance.EscribirLog("-" + nombreUnidad + ahoraManeja + TierEnergia + deEnergia);


        RemoverBuffNombre("Energizado"); //Remueve el buff y lo actualiza segun nivel nuevo de energía
        if (TierEnergia == 1)
        {
            /////////////////////////////////////////////
            //BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "Energizado";
            buff.boolfDebufftBuff = true;
            buff.DuracionBuffRondas = -1;
            buff.cantDanioPorcentaje += 10;
            buff.cantCritDado += 1;
            buff.AplicarBuff(this);
            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, this.gameObject);
        }
        else if (TierEnergia == 2)
        {
            /////////////////////////////////////////////
            //BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "Energizado";
            buff.boolfDebufftBuff = true;
            buff.cantDanioPorcentaje += 25;
             buff.DuracionBuffRondas = -1;
            buff.cantCritDado += 1;
            buff.cantAPMax += 1;
            buff.AplicarBuff(this);
            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, this.gameObject);
        }
        else if(TierEnergia == 3)
        { 
              /////////////////////////////////////////////
            //BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "Energizado";
            buff.boolfDebufftBuff = true;
            buff.cantDanioPorcentaje += 40;
             buff.DuracionBuffRondas = -1;
            buff.cantCritDado += 2;
            buff.cantAPMax += 2;
            buff.AplicarBuff(this);
            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, this.gameObject);
        }


    }
    public int ObtenerEnergia()
    {
        return TierEnergia;
    }
}





