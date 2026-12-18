using System.Collections.Generic;
using UnityEngine;

/// <summary>Variante de Provocar que obliga a elegir al causante como blanco primario.</summary>
internal static class ProvocacionObjetivo
{
   public const int DuracionPorDefecto = 1;

   internal static Unidad BuscarCausante(Unidad unidad, List<Buff> buffer)
   {
      if (!unidad || unidad.CasillaPosicion == null) return null;
      unidad.GetComponents(buffer);
      foreach (var buff in buffer)
      {
         if (!buff || buff.RemocionAplicada || !buff.exigeObjetivoProvocador || buff.DuracionBuffRondas == 0)
            continue;
         Unidad causante = buff.unidadOrigen;
         if (!causante || !causante.gameObject.activeInHierarchy || causante.HP_actual <= 0
            || causante.CasillaPosicion == null || causante.CasillaPosicion.lado == unidad.CasillaPosicion.lado)
            continue;
         if (causante.CasillaPosicion.Presente != causante.gameObject
            && (!causante.CasillaPosicion.Presente
               || causante.CasillaPosicion.Presente.GetComponent<Unidad>() != causante))
            continue;
         return causante;
      }
      return null;
   }

   internal static bool HabilidadCompatible(Habilidad habilidad) => habilidad != null && habilidad.esHostil
      && !habilidad.poneTrampas && !habilidad.poneObstaculo;

   internal static bool PermiteSeleccion(Habilidad habilidad, Unidad causante, Casilla centro,
      List<object> objetivos)
   {
      if (causante == null) return true;
      if (!HabilidadCompatible(habilidad) || objetivos == null || !objetivos.Contains(causante)) return false;
      bool esArea = habilidad.esZonal || habilidad.enArea != 0 || objetivos.Count != 1 || habilidad.targetEspecial > 0;
      if (!esArea) return centro == null || centro == causante.CasillaPosicion;
      // Una unión de blancos incluye al provocador en muchos casos; eso no alcanza.
      // El centro elegido tiene que ser suyo, y el área puede alcanzar a otros después.
      return centro != null && centro == causante.CasillaPosicion;
   }

   public static bool Aplicar(Unidad objetivo, Unidad origen, int duracion = DuracionPorDefecto)
   {
      if (!objetivo || !origen || objetivo == origen || objetivo.HP_actual <= 0
         || objetivo.GetComponent<IAUnidad>() != null || duracion <= 0
         || objetivo.CasillaPosicion == null || origen.CasillaPosicion == null
         || objetivo.CasillaPosicion.lado == origen.CasillaPosicion.lado || origen.HP_actual <= 0) return false;

      foreach (var existente in objetivo.GetComponents<Buff>())
      {
         if (existente && !existente.RemocionAplicada && existente.exigeObjetivoProvocador && existente.unidadOrigen == origen)
         {
            existente.DuracionBuffRondas = Mathf.Max(existente.DuracionBuffRondas, duracion);
            return true;
         }
      }

      var buff = objetivo.gameObject.AddComponent<Buff>();
      buff.buffNombre = Unidad.BuffNombreProvocado;
      buff.buffDescr = BitacoraTextos.T("Solo puede usar habilidades hostiles dirigidas a quien lo provocó. Puede moverse o terminar el turno.",
         "Can only use hostile abilities aimed at the taunter. Can still move or end its turn.",
         "Só pode usar habilidades hostis contra quem o provocou. Ainda pode se mover ou encerrar o turno.",
         "只能使用以挑衅者为目标的敌对技能。仍可移动或结束回合。");
      buff.boolfDebufftBuff = false;
      buff.exigeObjetivoProvocador = true;
      buff.DuracionBuffRondas = duracion;
      // Comparte la etiqueta del estado con el Provocar de Duelista, pero no lo sustituye.
      buff.AplicarBuff(objetivo, origen);
      return true;
   }

   internal static string Mensaje() => BitacoraTextos.T("Provocado: apunta a quien te provocó, muévete o termina el turno.",
      "Provoked: aim at the taunter, move, or end your turn.",
      "Provocado: mire em quem provocou, mova-se ou encerre o turno.",
      "被挑衅：瞄准挑衅者、移动或结束回合。");
}
