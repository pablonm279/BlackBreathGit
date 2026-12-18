#if UNITY_EDITOR || ESTUDIO_BATALLA
using System.Collections.Generic;
using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>
  /// Tiradas forzadas del Estudio. Afecta los d20 que pasan por SuerteCombate (ataques de héroes y de la IA,
  /// tiradas de salvación). "maxima" = siempre 20, "minima" = siempre 1.
  /// </summary>
  public static class EstudioDados
  {
    public static int ModoHeroes;    // 0 normal, 1 maxima, 2 minima
    public static int ModoEnemigos;  // 0 normal, 1 maxima, 2 minima

    static readonly Dictionary<Unidad, int> proximas = new Dictionary<Unidad, int>();

    public static void Configurar(EstudioEscena escena)
    {
      ModoHeroes = EstudioCatalogo.IndiceSuerte(escena != null ? escena.suerteHeroes : null);
      ModoEnemigos = EstudioCatalogo.IndiceSuerte(escena != null ? escena.suerteEnemigos : null);
      proximas.Clear();
    }

    /// <summary>La próxima tirada d20 de esa unidad sale con ese valor (1..20).</summary>
    public static void ForzarProxima(Unidad unidad, int valor)
    {
      if (unidad != null)
      {
        proximas[unidad] = Mathf.Clamp(valor, 1, 20);
      }
    }

    public static void Quitar(Unidad unidad)
    {
      if (unidad != null)
      {
        proximas.Remove(unidad);
      }
    }

    public static void Limpiar()
    {
      proximas.Clear();
    }

    public static int Ajustar(Unidad duenio, int dado)
    {
      if (duenio == null)
      {
        return dado;
      }

      if (proximas.TryGetValue(duenio, out int forzado))
      {
        proximas.Remove(duenio);
        EstudioMarcadores.Registrar("dado_forzado", duenio, null, forzado.ToString());
        return forzado;
      }

      int modo = EsHeroe(duenio) ? ModoHeroes : ModoEnemigos;
      return modo == 1 ? 20 : modo == 2 ? 1 : dado;
    }

    public static bool EsHeroe(Unidad u)
    {
      BattleManager bm = BattleManager.Instance;
      if (u == null || bm == null)
      {
        return false;
      }

      if (u.CasillaPosicion != null && bm.ladoB != null && bm.ladoB.casillasLado.Contains(u.CasillaPosicion))
      {
        return true;
      }

      return bm.ladoB != null && bm.ladoB.unidadesLado.Contains(u);
    }
  }
}
#endif
