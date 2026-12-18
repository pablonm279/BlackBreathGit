using System.Collections.Generic;
using UnityEngine;

// Logica de campania del Alabardero (IDClase 7): actividades 22 Costear Banquete, 23 Presuncion y 24 Donaciones.
// CampaignManager.ResolverCicloActividad delega aca cada ciclo de 24 h; btnActividad avisa al elegir Presuncion.
public static class AlabarderoCampania
{
  public const int ActividadCostearBanquete = 22;
  public const int ActividadPresuncion = 23;
  public const int ActividadDonaciones = 24;

  public const int DificultadPresuncion = 8;
  public const int DificultadDonaciones = 9;
  public const int DanioPorcentajePresuncion = 15;
  public const int EsperanzaBanquete = 10;
  const float HorasMoral = 24f;

  public static bool EsActividadAlabardero(int idActividad)
  {
    return idActividad == ActividadCostearBanquete || idActividad == ActividadPresuncion || idActividad == ActividadDonaciones;
  }

  public static void ResolverCiclo(CampaignManager cm, Personaje pers)
  {
    if (cm == null || pers == null) { return; }
    switch (pers.ActividadSeleccionada)
    {
      case ActividadCostearBanquete: ResolverBanquete(cm, pers); break;
      case ActividadPresuncion: ResolverPresuncion(cm, pers, false); break;
      case ActividadDonaciones: ResolverDonaciones(cm, pers); break;
    }
  }

  // ------------------------------------------------------------------ Costear Banquete
  // Misma racion diaria que come la caravana al amanecer (CampaignManager.ObtenerConsumoDiarioSuministros).
  public static float CalcularConsumoDescansoBase(CampaignManager cm)
  {
    return cm != null ? cm.ObtenerConsumoDiarioSuministros() : 0f;
  }

  public static int CalcularCostoBanquete(CampaignManager cm)
  {
    return Mathf.Max(0, (int)(CalcularConsumoDescansoBase(cm) / 3f));
  }

  static void ResolverBanquete(CampaignManager cm, Personaje pers)
  {
    int costo = CalcularCostoBanquete(cm);
    if (cm.GetSuministrosActuales() < costo)
    {
      cm.EscribirLog("-" + pers.sNombre + AlabarderoComun.L(
        $" no puede costear el banquete: faltan suministros (necesita {costo}).",
        $" cannot pay for the banquet: not enough supplies (needs {costo}).",
        $" não pode custear o banquete: faltam suprimentos (precisa de {costo}).",
        $" 无法操办宴席：补给不足（需要 {costo}）。"));
      return;
    }

    cm.CambiarSuministrosActuales(-costo);
    bool sumaEnergia = cm.GetFatigaActual() > -1; // -1 (Energicos) es el tope que tambien usa Descansar
    if (sumaEnergia) { cm.CambiarFatigaActual(-1); }
    cm.CambiarEsperanzaActual(EsperanzaBanquete);
    cm.EscribirLog("-" + pers.sNombre + AlabarderoComun.L(
      $" costea un banquete para la caravana (-{costo} suministros): " + (sumaEnergia ? "+1 Energía, " : "") + $"+{EsperanzaBanquete} Esperanza.",
      $" pays for a banquet for the caravan (-{costo} supplies): " + (sumaEnergia ? "+1 Energy, " : "") + $"+{EsperanzaBanquete} Hope.",
      $" custeia um banquete para a caravana (-{costo} suprimentos): " + (sumaEnergia ? "+1 Energia, " : "") + $"+{EsperanzaBanquete} Esperança.",
      $" 为车队操办宴席（-{costo} 补给）：" + (sumaEnergia ? "精力 +1，" : "") + $"希望 +{EsperanzaBanquete}。"));
  }

  // ------------------------------------------------------------------ Presuncion
  // Al elegirla y en cada ciclo de 24 h: Moral Alta 24 h y +15% Daño en el proximo combate (sin +Valentia: ya la da la Moral Alta).
  // Cada compañero tira Salvacion Mental DC 8: si falla, Moral Baja 24 h.
  public static void AlSeleccionarActividad(Personaje pers, int actividadAnterior)
  {
    if (pers == null || pers.ActividadSeleccionada != ActividadPresuncion || actividadAnterior == ActividadPresuncion) { return; }
    CampaignManager cm = CampaignManager.Instance;
    if (cm == null) { return; }
    ResolverPresuncion(cm, pers, true);
  }

  static void ResolverPresuncion(CampaignManager cm, Personaje pers, bool alSeleccionar)
  {
    pers.AplicarMoralAltaHoras(HorasMoral, DiarioPersonal.Orgullo);
    pers.presuncionValentiaPendiente = true;
    List<string> molestos = TiradasMoralBajaCompaneros(cm, pers, DificultadPresuncion);

    string resumen = molestos.Count > 0 ? string.Join(", ", molestos) : AlabarderoComun.L("nadie", "no one", "ninguém", "无人");
    cm.EscribirLog("-" + pers.sNombre + AlabarderoComun.L(
      $" presume ante la caravana: Moral Alta y +{DanioPorcentajePresuncion}% Daño en el próximo combate. Molestos (Moral Baja): " + resumen + ".",
      $" shows off before the caravan: High Morale and +{DanioPorcentajePresuncion}% Damage in the next battle. Annoyed (Low Morale): " + resumen + ".",
      $" se exibe para a caravana: Moral Alta e +{DanioPorcentajePresuncion}% de Dano no próximo combate. Irritados (Moral Baixa): " + resumen + ".",
      $" 在车队面前炫耀：士气高昂，下一场战斗伤害 +{DanioPorcentajePresuncion}%。被惹恼者（士气低落）：" + resumen + "。"));

    if (alSeleccionar) { cm.scMenuPersonajes?.RefrescarListaVisual(); }
  }

  // Llamado por AdministradorEscenas al armar el combate.
  public static bool ConsumirBonoPresuncion(Personaje pers)
  {
    if (pers == null || !pers.presuncionValentiaPendiente) { return false; }
    pers.presuncionValentiaPendiente = false;
    return true;
  }

  // ------------------------------------------------------------------ Donaciones
  // Cada 24 h dona oro a la caravana igual a Esperanza x 2. Cada compañero tira Salvacion Mental DC 9: si falla, Moral Baja 24 h.
  static void ResolverDonaciones(CampaignManager cm, Personaje pers)
  {
    int oro = Mathf.Max(0, cm.GetEsperanzaActual() * 2);
    if (oro > 0) { cm.CambiarOroActual(oro); }
    // Al Alabardero no le gusta donar: la TS Mental la tira el mismo (pedido de Pablo, 2026-12-06).
    int tirada = Random.Range(1, 21) + cm.ObtenerTSMentalTotalCampania(pers);
    bool falla = tirada < DificultadDonaciones;
    if (falla) { pers.AplicarMoralBajaHoras(HorasMoral, DiarioPersonal.Donar); }

    cm.EscribirLog("-" + pers.sNombre + AlabarderoComun.L(
      $" dona {oro} de Oro de su fortuna a la caravana." + (falla ? " Le duele: Moral Baja." : ""),
      $" donates {oro} Gold from their fortune to the caravan." + (falla ? " It stings: Low Morale." : ""),
      $" doa {oro} de Ouro da sua fortuna à caravana." + (falla ? " Dói: Moral Baixa." : ""),
      $" 从自家财富中向车队捐出 {oro} 金币。" + (falla ? "心疼不已：士气低落。" : "")));
  }

  static List<string> TiradasMoralBajaCompaneros(CampaignManager cm, Personaje pers, int dificultad)
  {
    List<string> fallan = new List<string>();
    if (cm.scMenuPersonajes == null || cm.scMenuPersonajes.listaPersonajes == null) { return fallan; }

    foreach (Personaje otro in cm.scMenuPersonajes.listaPersonajes)
    {
      if (otro == null || otro == pers || otro.Camp_Muerto) { continue; }
      int resultado = Random.Range(1, 21) + cm.ObtenerTSMentalTotalCampania(otro);
      if (resultado < dificultad)
      {
        otro.AplicarMoralBajaHoras(HorasMoral, DiarioPersonal.Molestia + pers.sNombre);
        fallan.Add(otro.sNombre);
      }
    }
    return fallan;
  }
}
