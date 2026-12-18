using System.Collections;
using System.Collections.Generic;
using UnityEngine;




public class Cons_SimboloArcanoProteccion : Consumible
{

    void Awake()
    {
      sNombreItem = TRADU.i.Traducir("Símbolo de Protección Arcano");
      itemDescripcion = BitacoraTextos.T("Otorga +15% de resistencia contra todos los elementos. Dura 4 turnos.", "Grants +15% resistance against all elements. Lasts 4 turns.", "Concede +15% de resistência contra todos os elementos. Dura 4 turnos.", "获得 +15% 全元素抗性。持续 4 回合。");

    }

  public override void UsarConsumible(Unidad unidad)
  {
    /////////////////////////////////////////////
    //BUFF ---- Así se aplica un buff/debuff
    Buff buff = new Buff();
    buff.buffNombre = "Protección Arcana";
    buff.boolfDebufftBuff = true;
    buff.DuracionBuffRondas = 3;
    buff.cantResAci += 3;
    buff.cantResFue += 3;
    buff.cantResHie += 3;
    buff.cantResRay += 3;
    buff.cantResArc += 3;
    buff.AplicarBuff(unidad);
    // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
    Buff buffComponent = ComponentCopier.CopyComponent(buff, unidad.gameObject);

    // Actualiza la información del personaje en la interfaz de usuario
    BattleManager.Instance.scUIInfoChar.RefrescarSiVisible(unidad);
    }

}




