using System.Collections;
using System.Collections.Generic;
using UnityEngine;




public class Cons_ElixirResistenciaAcido : Consumible
{

  void Awake()
  {
    sNombreItem = TRADU.i.Traducir("Elixir de Resistencia al Ácido");
        itemDescripcion = BitacoraTextos.T("Aumenta la resistencia al ácido un 25% por el combate.", "Increases acid resistance by 25% for the combat.", "Aumenta a resistência ao ácido em 25% durante o combate.", "本场战斗中酸性抗性 +25%。");

    }

    public override void UsarConsumible(Unidad unidad)
    {
       /////////////////////////////////////////////
       //BUFF ---- Así se aplica un buff/debuff
       Buff buff = new Buff();
       buff.buffNombre = "Elixir de Resistencia al Ácido";
       buff.boolfDebufftBuff = true;
       buff.DuracionBuffRondas = -1;
       buff.cantResAci += 5; // Aumenta la resistencia al Ácido en 5
       buff.AplicarBuff(unidad);
       // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
       Buff buffComponent = ComponentCopier.CopyComponent(buff, unidad.gameObject);
    }

}



