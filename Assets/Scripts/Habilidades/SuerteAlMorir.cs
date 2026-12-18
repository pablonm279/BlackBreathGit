using UnityEngine;

/// <summary>Entrega Buena Suerte sólo cuando el motor acredita la causa de muerte.</summary>
public sealed class SuerteAlMorir : MonoBehaviour
{
   [SerializeField] int turnos = SuerteCombate.TurnosPorDefecto;
   bool otorgada;

   internal void NotificarMuerteAcreditada(Unidad victima, Unidad causante)
   {
      if (otorgada || !victima || !causante || victima == causante || causante.HP_actual <= 0
         || !causante.gameObject.activeInHierarchy || causante.CasillaPosicion == null) return;
      otorgada = true;
      SuerteCombate.Aplicar(causante, victima, true, turnos, garantizarTurnoCompleto: true);
      HadaCenizaVfx.BuenaSuerte(victima, causante);
   }
}
