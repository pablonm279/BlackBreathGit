using UnityEngine;

namespace EstudioBatalla
{
  /// <summary>
  /// Punto de entrada del Estudio de Batalla. Los ganchos del juego llaman solo a esta clase.
  /// Fuera del editor y de los builds con el define ESTUDIO_BATALLA todo queda apagado y sin costo.
  /// </summary>
  public static class ModoEstudio
  {
#if UNITY_EDITOR || ESTUDIO_BATALLA
    public static bool Activo { get; internal set; }

    /// <summary>Gancho en AdministradorEscenas.FinDeBatalla: en el Estudio la batalla no vuelve a la campaña.</summary>
    public static bool InterceptarFinDeBatalla(int resultado)
    {
      // En una situación de campaña la batalla vuelve al mapa como en el juego.
      if (!Activo || EstudioDirector.Instancia == null || EstudioDirector.Instancia.Fase == FaseEstudio.Campania)
      {
        return false;
      }

      EstudioDirector.Instancia.AlTerminarBatalla(resultado);
      return true;
    }

    /// <summary>Gancho en CatalogoEventosCampania.TryObtenerEventoAleatorio: el próximo evento lo elige el Estudio.</summary>
    public static bool EventoForzado(out int idEvento)
    {
      idEvento = 0;
      return Activo && EstudioCampania.ConsumirEventoForzado(out idEvento);
    }

    /// <summary>Gancho en SuerteCombate.AjustarD20YaTirado: permite forzar tiradas por bando o por unidad.</summary>
    public static int AjustarD20(Unidad duenio, int dado)
    {
      return Activo ? EstudioDados.Ajustar(duenio, dado) : dado;
    }

    /// <summary>Gancho en BattleManager.ReforzarFocoCamaraImpacto: críticos y golpes mortales para los marcadores.</summary>
    public static void NotificarImpacto(Unidad causante, Unidad objetivo, bool critico, bool muerte)
    {
      if (Activo)
      {
        EstudioMarcadores.RegistrarImpacto(causante, objetivo, critico, muerte);
      }
    }
#else
    public static bool Activo => false;
    public static bool InterceptarFinDeBatalla(int resultado) => false;
    public static bool EventoForzado(out int idEvento) { idEvento = 0; return false; }
    public static int AjustarD20(Unidad duenio, int dado) => dado;
    public static void NotificarImpacto(Unidad causante, Unidad objetivo, bool critico, bool muerte) { }
#endif
  }
}
