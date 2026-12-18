using UnityEngine;

// Marca una unidad de combate como miliciano PROPIO de la caravana (plantel persistente).
// Los refuerzos externos que comparten prefab (patrulla del Cuartel de Serria) no llevan este componente:
// no ocupan capacidad, no reciben las mejoras de la milicia y su muerte no afecta al plantel.
[DisallowMultipleComponent]
public sealed class MilicianoEnCombate : MonoBehaviour
{
  [SerializeField] private string idMiliciano;
  [SerializeField] private TipoMiliciano tipo;
  private bool bonificacionAplicada;
  private BonificacionMilicia bonificacion;

  public string IdMiliciano => idMiliciano;
  public TipoMiliciano Tipo => tipo;
  public BonificacionMilicia Bonificacion => bonificacion;

  internal void Configurar(string id, TipoMiliciano tipoMiliciano)
  {
    idMiliciano = id;
    tipo = tipoMiliciano;
  }

  // Se aplica una sola vez sobre la instancia (despues de Awake, asi el +Ataque cuenta como modificador de la IA).
  public void AplicarBonificacion(Unidad unidad, BonificacionMilicia bono)
  {
    if (bonificacionAplicada || unidad == null)
    {
      return;
    }

    bonificacionAplicada = true;
    bonificacion = bono;
    if (bono.vidaMaxima != 0)
    {
      unidad.mod_maxHP = Mathf.Max(1f, unidad.mod_maxHP + bono.vidaMaxima);
      unidad.HP_actual = unidad.mod_maxHP; // entra siempre con la vida completa
    }
    unidad.mod_Ataque += bono.ataque;
    unidad.mod_DanioPorcentaje += bono.danioPorcentaje;
    unidad.mod_Defensa += bono.defensa;
    unidad.ActualizarBarraVidaPropia();
  }

  public static bool EsMilicianoPropio(Unidad unidad, out string id)
  {
    id = null;
    if (unidad == null || !unidad.TryGetComponent(out MilicianoEnCombate marca) || string.IsNullOrEmpty(marca.idMiliciano))
    {
      return false;
    }

    id = marca.idMiliciano;
    return true;
  }

  public static bool EsMilicianoPropio(Unidad unidad) => EsMilicianoPropio(unidad, out _);

  // Llamado desde Unidad.UnidadMuere.
  public static void NotificarMuerte(Unidad unidad)
  {
    if (EsMilicianoPropio(unidad, out string id))
    {
      CampaignManager.Instance?.milicia?.RegistrarBaja(id);
    }
  }
}
