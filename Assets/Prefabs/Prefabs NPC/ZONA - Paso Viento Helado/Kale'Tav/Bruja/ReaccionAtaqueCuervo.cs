using System.Collections;
using System.Collections.Generic;
//using UnityEditor.SearchService;
using UnityEngine;
using System.Threading.Tasks;

public class ReaccionAtaqueCuervo : Reaccion
{
   IAAtaqueCuervo ataqueCuervo;
   int rondaReaccion = -1;
   readonly HashSet<Unidad> atacantesEstaRonda = new HashSet<Unidad>();
   void Start()
   {

    TipoTrigger =2;
    usos = 100;

    permanente = true;
    scEstaUnidad = gameObject.GetComponent<Unidad>();
    ataqueCuervo =  gameObject.GetComponent<IAAtaqueCuervo>();


    descripcion = BitacoraTextos.T(
      "Reacción: El cuervo atacará los ojos de quien lastime a su maestra.",
      "Reaction: The crow will attack the eyes of anyone who harms its master.",
      "Reação: O corvo atacará os olhos de quem ferir sua mestra.",
      "反应：乌鸦会啄击伤害其女主人者的双眼。");

   }

     public async override void AplicarEfectos(Unidad uTriggerer, bool melee, float variableFlexible1 = 0,  float variableFlexible2 = 0)
     {
        if (uTriggerer == null || scEstaUnidad == null || ataqueCuervo == null || scEstaUnidad.HP_actual <= 0f)
        {
          return;
        }

        // Solo reacciona a golpes dados durante el turno del propio atacante: no a danos por tiempo,
        // estados, trampas u otros efectos que se resuelven en el turno de otra unidad.
        if (BattleManager.Instance == null || BattleManager.Instance.unidadActiva != uTriggerer)
        {
          return;
        }

        EnemigoUnidadBrujaKaleTav scEstaBruja = scEstaUnidad.GetComponent<EnemigoUnidadBrujaKaleTav>();
        if (scEstaBruja == null || scEstaBruja.CuervoOcupado)
        {
          return; // el cuervo todavia esta fuera de un ataque anterior
        }

        // Una vez por atacante por ronda
        int rondaActual = BattleManager.Instance.RondaNro;
        if (rondaReaccion != rondaActual)
        {
          rondaReaccion = rondaActual;
          atacantesEstaRonda.Clear();
        }
        if (!atacantesEstaRonda.Add(uTriggerer)) return;

        // El log se escribe al empezar la secuencia, antes de que el cuervo vuele, para que se entienda la causa.
        string nombreBruja = BitacoraTextos.Existente(scEstaUnidad.uNombre);
        BattleManager.Instance.EscribirLog(BitacoraTextos.T(
            nombreBruja + " reacciona con Ataque Cuervo.",
            nombreBruja + " reacts with Crow Attack.",
            nombreBruja + " reage com Ataque do Corvo.",
            nombreBruja + "以乌鸦攻击作出反应。"));

        //---------------Ataque Cuervo Ojos----------------
        // Secuencia: rotulo -> el cuervo sale del hombro -> vuela en arco -> pica (aca cae el efecto) -> vuelve.
        AudioCombateVariado.Sonar("AudioNPC/Acciones/IAAtaqueCuervo", .54f, .22f);
        await scEstaBruja.AnimarAtaqueCuervoAsync(uTriggerer, () => ataqueCuervo.AplicarEfectosCuervo(uTriggerer, false), false, false); // false: la bruja no cambia de pose
        //--------------------------
        usos--;
        if(usos == 0)
        {
          Destroy(this);
        }

    }


}



