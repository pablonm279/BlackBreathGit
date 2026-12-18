using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Data.Common;

public class EnemigoUnidadRufianMazo : Unidad
{
    bool yaEnfurecio = false;
    public async override void RecibirDanio(float danio, int tipoDanio, bool esCritico, Unidad uCausante, int delayefectos = 0, bool ignorarEscudo = false)
    {
        base.RecibirDanio(danio, tipoDanio, esCritico, uCausante, delayefectos, ignorarEscudo);

        Invoke("EnfurecerRufian", 1.5f);

    }
   
    void EnfurecerRufian()
    {
          if (HP_actual <= 20 && !yaEnfurecio)
        {
            yaEnfurecio = true;
            if(HP_actual>0) {
                SecuenciaNPC.De(this)?.Lanzar("Furia");
                VfxKit.Rafaga(VfxKit.Pies(this),new Color(.67f,.28f,.15f),new Color(.72f,.55f,.38f),8,
                    new VfxKit.Particulas {radio=.16f,velMin=.28f,velMax=.78f,tamMin=.014f,tamMax=.042f,vidaMin=.26f,vidaMax=.48f,alphaPico=.66f});
            }
            //Reacciona enfurecido

            // BUFF ---- Así se aplica un buff/debuff
            Buff buff = new Buff();
            buff.buffNombre = "<b>¡Enfurecido!</b>";
            buff.boolfDebufftBuff = true;
            buff.DuracionBuffRondas = 2;
            buff.cantDanioPorcentaje += 15;
            buff.cantDefensa -= 2;
            buff.cantTsMental += 2;
            buff.cantAPMax += 1;
            buff.AplicarBuff(this);
            // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
            Buff buffComponent = ComponentCopier.CopyComponent(buff, this.gameObject);

        }
    }

}





