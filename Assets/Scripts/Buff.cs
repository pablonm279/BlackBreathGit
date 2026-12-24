using System.Collections.Generic;
using UnityEngine;

public class Buff : MonoBehaviour
{
  public bool RemocionAplicada { get; private set; }

  void Start() => KaleTavVFX.Vincular(this);

  public string buffNombre;
  public string buffDescr;
  public bool exigeObjetivoProvocador; // variante que restringe el blanco primario hasta su salida o muerte
  // Si true, no genera texto flotante al aplicar/remover (útil para buffs iniciales de pelea, clima, etc.)
  public bool suprimeTextoFlotante = false;
  public bool suprimeLogCombate = false;
  // Si true, este buff/debuff muestra texto flotante incluso durante el silenciamiento del inicio de combate.
  public bool forzarTextoFlotanteInicioCombate = false;

  public bool boolfDebufftBuff; //Si se considera buff true, o debuff false
  public float percHPMax;
  public float cantHPMax;

  public float percIniciativa;
  public float cantIniciativa;

  public float percAPMax;
  public float cantAPMax;

  public float percPMMax;
  public float cantPMMax;

  public float percAtFue;
  public float cantAtFue;

  public float percAtAgi;
  public float cantAtAgi;

  public float percAtFPod;
  public float cantAtPod;

  public float percArmadura;
  public float cantArmadura;

  public float percResFue;
  public float cantResFue;
  public float percResHie;
  public float cantResHie;
  public float percResRay;
  public float cantResRay;
  public float percResAci;
  public float cantResAci;
  public float percResArc;
  public float cantResArc;
  public float percResNec;
  public float cantResNec;
  public float percResDiv;
  public float cantResDiv;
  public float cantBarrera;

  
  public int cantDamBonusElementalFue;
  public int cantDamBonusElementalHie;
  public int cantDamBonusElementalRay;
  public int cantDamBonusElementalAci;
  public int cantDamBonusElementalArc;
  public int cantDamBonusElementalNec;
  public int cantDamBonusElementalDiv;
  public int cantPenetracionArmadura;

  public int cantReduccionDanioRecibidoPorcentaje;
  public int cantReduccionDanioCriticoRecibidoPorcentaje;
  public int cantAumentoDanioCriticoRecibidoPorcentaje;
  public int cantResistenciaEstadosPorcentaje;
  public int cantResistenciaMagicaPorcentaje;
  public int cantEspinasDanioPlano;
  public int cantEspinasDanioPorcentaje;

  public float percDefensa;
  public float cantDefensa;

  public float percAtaque;
  public float cantAtaque;

  public float cantDanioPorcentaje; //Para buffs estilo +10% daño, no se usaráan +2 de daño por ejemplo. Tiene mas sentido en porcentaje.

  public float cantCritDado;
  public float cantCritDadoRecibido;
  
  public float percCritDaño; // puntos de % que se suman al bono (la base suele ser 0: multiplicarla no hacía nada)
  public float cantCritDaño;

  public float percTsReflejos;
  public float cantTsReflejos;

  public float percTsFortaleza;
  public float cantTsFortaleza;

  public float percTsMental;
  public float cantTsMental;

  public int DuracionBuffRondas; // -1 para permanentes
  public bool omitirSiguienteReduccionDuracion;

  public GameObject goVFX;

  public bool esBuffVisibleUI = true;   //Si el buff se muestra en la UI de buffs del jugador, por defecto true.
  public bool ocultarEnBarraVida = false; //Si true, sigue visible en InfoChar pero no en la barra de vida.

  public bool esRemovible = true; //Si el buff se puede remover, o es permanente. Por defecto es true.
  public bool esStackeable = true; //Si el buff se puede tener varias veces. Por defecto es true.
    public void AplicarBuff(Unidad unidad, Unidad Origen = null, bool removible = true)
    {
        esRemovible = removible; // Si se puede remover con habilidades, etc.
        if (unidad.TieneBuffNombre(buffNombre) && !esStackeable) { return; } // Si no es stackeable y ya lo tiene, no hace nada.
        unidadOrigen = Origen;

        if (percHPMax != 0) { unidad.mod_maxHP *= 1 + percHPMax / 100; }
        if (cantHPMax != 0) { unidad.mod_maxHP += cantHPMax; }

        if (percIniciativa != 0) { unidad.mod_iniciativa *= 1 + percIniciativa / 100; }
        if (cantIniciativa != 0) { unidad.mod_iniciativa += cantIniciativa; }

        if (percAPMax != 0) { unidad.mod_maxAccionP *= 1 + percAPMax / 100; }
        if (cantAPMax != 0) { unidad.mod_maxAccionP += cantAPMax; }

        if (percPMMax != 0) { unidad.mod_maxValentiaP *= 1 + percPMMax / 100; }
        if (cantPMMax != 0) { unidad.mod_maxValentiaP += cantPMMax; }

        if (percAtFue != 0) { unidad.mod_CarFuerza *= 1 + percAtFue / 100; }
        if (cantAtFue != 0) { unidad.mod_CarFuerza += cantAtFue; }

        if (percAtAgi != 0) { unidad.mod_CarAgilidad *= 1 + percAtAgi / 100; }
        if (cantAtAgi != 0) { unidad.mod_CarAgilidad += cantAtAgi; }

        if (percAtFPod != 0) { unidad.mod_CarPoder *= 1 + percAtFPod / 100; }
        if (cantAtPod != 0) { unidad.mod_CarPoder += cantAtPod; }

        if (percArmadura != 0) { unidad.mod_Armadura *= 1 + percArmadura / 100; }
        if (cantArmadura != 0) { unidad.mod_Armadura += cantArmadura; }

        if (percResFue != 0) { unidad.mod_ResFuego *= 1 + percResFue / 100; }
        if (cantResFue != 0) { unidad.mod_ResFuego += cantResFue; }

        if (percResHie != 0) { unidad.mod_ResHielo *= 1 + percResHie / 100; }
        if (cantResHie != 0) { unidad.mod_ResHielo += cantResHie; }

        if (percResRay != 0) { unidad.mod_ResRayo *= 1 + percResRay / 100; }
        if (cantResRay != 0) { unidad.mod_ResRayo += cantResRay; }

        if (percResAci != 0) { unidad.mod_ResAcido *= 1 + percResAci / 100; }
        if (cantResAci != 0) { unidad.mod_ResAcido += cantResAci; }

        if (percResArc != 0) { unidad.mod_ResArcano *= 1 + percResArc / 100; }
        if (cantResArc != 0) { unidad.mod_ResArcano += cantResArc; }

        if (percResNec != 0) { unidad.mod_ResNecro *= 1 + percResNec / 100; }
        if (cantResNec != 0) { unidad.mod_ResNecro += cantResNec; }

        if (percResDiv != 0) { unidad.mod_ResDivino *= 1 + percResDiv / 100; }
        if (cantResDiv != 0) { unidad.mod_ResDivino += cantResDiv; }

        if (cantDamBonusElementalAci != 0) { unidad.bonusdam_acido += cantDamBonusElementalAci; }
        if (cantDamBonusElementalArc != 0) { unidad.bonusdam_arcano += cantDamBonusElementalArc; }
        if (cantDamBonusElementalFue != 0) { unidad.bonusdam_fuego += cantDamBonusElementalFue; }
        if (cantDamBonusElementalHie != 0) { unidad.bonusdam_hielo += cantDamBonusElementalHie; }
        if (cantDamBonusElementalNec != 0) { unidad.bonusdam_necro += cantDamBonusElementalNec; }
        if (cantDamBonusElementalRay != 0) { unidad.bonusdam_rayo += cantDamBonusElementalRay; }
        if (cantDamBonusElementalDiv != 0) { unidad.bonusdam_divino += cantDamBonusElementalDiv; }
        if (cantPenetracionArmadura != 0) { unidad.penetracionArmaduraPlano += cantPenetracionArmadura; if (unidad.penetracionArmaduraPlano < 0) { unidad.penetracionArmaduraPlano = 0; } }

        if (cantReduccionDanioRecibidoPorcentaje != 0)
        {
            unidad.reduccionDanioRecibidoPorcentaje += cantReduccionDanioRecibidoPorcentaje;
            unidad.reduccionDanioRecibidoPorcentaje = Mathf.Clamp(unidad.reduccionDanioRecibidoPorcentaje, 0, 95);
        }
        if (cantReduccionDanioCriticoRecibidoPorcentaje != 0)
        {
            unidad.reduccionDanioCriticoRecibidoPorcentaje += cantReduccionDanioCriticoRecibidoPorcentaje;
            unidad.reduccionDanioCriticoRecibidoPorcentaje = Mathf.Clamp(unidad.reduccionDanioCriticoRecibidoPorcentaje, 0, 95);
        }
        if (cantAumentoDanioCriticoRecibidoPorcentaje != 0)
        {
            unidad.aumentoDanioCriticoRecibidoPorcentaje += cantAumentoDanioCriticoRecibidoPorcentaje;
            if (unidad.aumentoDanioCriticoRecibidoPorcentaje < 0) { unidad.aumentoDanioCriticoRecibidoPorcentaje = 0; }
        }
        if (cantResistenciaEstadosPorcentaje != 0)
        {
            unidad.resistenciaEstadosPorcentaje += cantResistenciaEstadosPorcentaje;
            unidad.resistenciaEstadosPorcentaje = Mathf.Clamp(unidad.resistenciaEstadosPorcentaje, 0, 100);
        }
        if (cantResistenciaMagicaPorcentaje != 0)
        {
            unidad.resistenciaMagicaPorcentaje += cantResistenciaMagicaPorcentaje;
            unidad.resistenciaMagicaPorcentaje = Mathf.Clamp(unidad.resistenciaMagicaPorcentaje, 0, 100);
        }
        if (cantEspinasDanioPlano != 0)
        {
            unidad.espinasDanioPlano += cantEspinasDanioPlano;
            if (unidad.espinasDanioPlano < 0) { unidad.espinasDanioPlano = 0; }
        }
        if (cantEspinasDanioPorcentaje != 0)
        {
            unidad.espinasDanioPorcentaje += cantEspinasDanioPorcentaje;
            if (unidad.espinasDanioPorcentaje < 0) { unidad.espinasDanioPorcentaje = 0; }
        }





        if (percDefensa != 0) { unidad.mod_Defensa *= 1 + percDefensa / 100; }
        if (cantDefensa != 0) { unidad.mod_Defensa += cantDefensa; }

        if (percAtaque != 0) { unidad.mod_Ataque *= 1 + percAtaque / 100; }
        if (cantAtaque != 0) { unidad.mod_Ataque += cantAtaque; }


        if (cantDanioPorcentaje != 0) { unidad.mod_DanioPorcentaje += cantDanioPorcentaje; }

        if (cantCritDado != 0) { unidad.mod_CriticoRangoDado += cantCritDado; }
        if (cantCritDadoRecibido != 0) { unidad.bonusCritDadoRecibido += cantCritDadoRecibido; }

        if (percCritDaño != 0) { unidad.mod_CriticoDañoBonus += percCritDaño; }
        if (cantCritDaño != 0) { unidad.mod_CriticoDañoBonus += cantCritDaño; }

        if (percTsReflejos != 0) { unidad.mod_TSReflejos *= 1 + percTsReflejos / 100; }
        if (cantTsReflejos != 0) { unidad.mod_TSReflejos += cantTsReflejos; }

        if (percTsFortaleza != 0) { unidad.mod_TSFortaleza *= 1 + percTsFortaleza / 100; }
        if (cantTsFortaleza != 0) { unidad.mod_TSFortaleza += cantTsFortaleza; }

        if (percTsMental != 0) { unidad.mod_TSMental *= 1 + percTsMental / 100; }
        if (cantTsMental != 0) { unidad.mod_TSMental += cantTsMental; }

        if (cantBarrera != 0) { unidad.barreraDeDanio += cantBarrera; }

        // Fuerza escala la vida maxima en tiempo real.
        unidad.RecalcularVidaPorFuerza(true);
        unidad.RecalcularDefensaPorAgilidad();
        unidad.RecalcularResElementalesPorPoder();

        if (boolfDebufftBuff && DuracionBuffRondas > 0 && EquipoEfectos.EcoBuff(unidad)) { DuracionBuffRondas++; } // Aura de Eco

        Color colorTexto = boolfDebufftBuff ? Color.cyan : Color.magenta;
        FloatingTextContext contextoTexto = FloatingTextContext.BuffApply;
        bool suprimirPorInicioCombate = BattleManager.Instance != null && BattleManager.Instance.silenciarLogCombate;
        string buffNombreTraducido = TraducirSeguro(buffNombre);
        if (!suprimeTextoFlotante && (!suprimirPorInicioCombate || forzarTextoFlotanteInicioCombate))
        {
            if (DuracionBuffRondas > 0)
            {
                unidad.GenerarTextoFlotante("+" + buffNombreTraducido + " " + DuracionBuffRondas + "T", colorTexto, contextoTexto);
            }
            else if (DuracionBuffRondas < 0)
            {
                unidad.GenerarTextoFlotante("+" + buffNombreTraducido, colorTexto, contextoTexto);
            }
        }

        string nombreUnidadLog = TraducirSeguro(unidad != null ? unidad.uNombre : null);
        string sBuff = nombreUnidadLog + TraducirSeguro(" recibe ") + buffNombreTraducido + ".";

        if (boolfDebufftBuff)
        {
            sBuff = $"<color=#06b897>{sBuff}</color>";
        }
        else
        {
            sBuff = $"<color=#b83406>{sBuff}</color>";
        }

        if (!suprimeLogCombate && BattleManager.Instance != null)
        {
            BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoBuff(sBuff, boolfDebufftBuff));
        }

        RuntimeAnalytics.TrackCombatBuff("applied", buffNombre, boolfDebufftBuff, unidad);
        // Repite el mismo patrón para otros atributos si es necesario...
    }

    private static string TraducirSeguro(string texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return string.Empty;
        }

        return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
    }

public void RemoverBuff(Unidad unidad)
{
    if (RemocionAplicada)
    {
        return;
    }

    RemocionAplicada = true;

    KaleTavVFX.Separar(this);

     //Manejo VFX Buff
    if(goVFX != null)//Si se asignó un VFX al crear el efecto, se destruye.
    {
       Destroy(goVFX);

    }
 
    if (percHPMax != 0) { unidad.mod_maxHP /= 1 + percHPMax / 100; }
    if (cantHPMax != 0) { unidad.mod_maxHP -= cantHPMax; }

    if (percIniciativa != 0) { unidad.mod_iniciativa /= 1 + percIniciativa / 100; }
    if (cantIniciativa != 0) { unidad.mod_iniciativa -= cantIniciativa; }

    if (percAPMax != 0) { unidad.mod_maxAccionP /= 1 + percAPMax / 100; }
    if (cantAPMax != 0) { unidad.mod_maxAccionP -= cantAPMax; }

    if (percPMMax != 0) { unidad.mod_maxValentiaP /= 1 + percPMMax / 100; }
    if (cantPMMax != 0) { unidad.mod_maxValentiaP -= cantPMMax; }

    if (percAtFue != 0) { unidad.mod_CarFuerza /= 1 + percAtFue / 100; }
    if (cantAtFue != 0) { unidad.mod_CarFuerza -= cantAtFue; }

    if (percAtAgi != 0) { unidad.mod_CarAgilidad /= 1 + percAtAgi / 100; }
    if (cantAtAgi != 0) { unidad.mod_CarAgilidad -= cantAtAgi; }

    if (percAtFPod != 0) { unidad.mod_CarPoder /= 1 + percAtFPod / 100; }
    if (cantAtPod != 0) { unidad.mod_CarPoder -= cantAtPod; }

    if (percArmadura != 0) { unidad.mod_Armadura /= 1 + percArmadura / 100; }
    if (cantArmadura != 0) { unidad.mod_Armadura -= cantArmadura; }

    if (percResFue != 0) { unidad.mod_ResFuego /= 1 + percResFue / 100; }
    if (cantResFue != 0) { unidad.mod_ResFuego -= cantResFue; }

    if (percResHie != 0) { unidad.mod_ResHielo /= 1 + percResHie / 100; }
    if (cantResHie != 0) { unidad.mod_ResHielo -= cantResHie; }

    if (percResRay != 0) { unidad.mod_ResRayo /= 1 + percResRay / 100; }
    if (cantResRay != 0) { unidad.mod_ResRayo -= cantResRay; }

    if (percResAci != 0) { unidad.mod_ResAcido /= 1 + percResAci / 100; }
    if (cantResAci != 0) { unidad.mod_ResAcido -= cantResAci; }

    if (percResArc != 0) { unidad.mod_ResArcano /= 1 + percResArc / 100; }
    if (cantResArc != 0) { unidad.mod_ResArcano -= cantResArc; }

    if (percResNec != 0) { unidad.mod_ResNecro /= 1 + percResNec / 100; }
    if (cantResNec != 0) { unidad.mod_ResNecro -= cantResNec; }

    if (percResDiv != 0) { unidad.mod_ResDivino /= 1 + percResDiv / 100; }
    if (cantResDiv != 0) { unidad.mod_ResDivino -= cantResDiv; }

    if (percDefensa != 0) { unidad.mod_Defensa /= 1 + percDefensa / 100; }
    if (cantDefensa != 0) { unidad.mod_Defensa -= cantDefensa; }

    if (percAtaque != 0) { unidad.mod_Ataque /= 1 + percAtaque / 100; }
    if (cantAtaque != 0) { unidad.mod_Ataque -= cantAtaque; }

   
    if (cantDanioPorcentaje != 0) { unidad.mod_DanioPorcentaje -= cantDanioPorcentaje; }

    if (cantCritDado != 0) { unidad.mod_CriticoRangoDado -= cantCritDado; }
    if (cantCritDadoRecibido != 0) { unidad.bonusCritDadoRecibido -= cantCritDadoRecibido; }
    
    if (percCritDaño != 0) { unidad.mod_CriticoDañoBonus -= percCritDaño; }
    if (cantCritDaño != 0) { unidad.mod_CriticoDañoBonus -= cantCritDaño; }

    if (percTsReflejos != 0) { unidad.mod_TSReflejos /= 1 + percTsReflejos / 100; }
    if (cantTsReflejos != 0) { unidad.mod_TSReflejos -= cantTsReflejos;  }

    if (percTsFortaleza != 0) { unidad.mod_TSFortaleza /= 1 + percTsFortaleza / 100; }
    if (cantTsFortaleza != 0) { unidad.mod_TSFortaleza -= cantTsFortaleza; }

    if (percTsMental != 0) { unidad.mod_TSMental /= 1 + percTsMental / 100; }
    if (cantTsMental != 0) { unidad.mod_TSMental -= cantTsMental; }

    if (cantBarrera != 0) { unidad.barreraDeDanio -= cantBarrera; if (unidad.barreraDeDanio < 0) { unidad.barreraDeDanio = 0; } }

    // Fuerza escala la vida maxima en tiempo real.
    unidad.RecalcularVidaPorFuerza(true);
    unidad.RecalcularDefensaPorAgilidad();
    unidad.RecalcularResElementalesPorPoder();

    if (cantDamBonusElementalAci != 0) { unidad.bonusdam_acido -= cantDamBonusElementalAci; }
    if (cantDamBonusElementalArc != 0) { unidad.bonusdam_arcano -= cantDamBonusElementalArc; }
    if (cantDamBonusElementalFue != 0) { unidad.bonusdam_fuego -= cantDamBonusElementalFue; }
    if (cantDamBonusElementalHie != 0) { unidad.bonusdam_hielo -= cantDamBonusElementalHie; }
    if (cantDamBonusElementalNec != 0) { unidad.bonusdam_necro -= cantDamBonusElementalNec; }
    if (cantDamBonusElementalRay != 0) { unidad.bonusdam_rayo -= cantDamBonusElementalRay; }
    if (cantDamBonusElementalDiv != 0) { unidad.bonusdam_divino -= cantDamBonusElementalDiv; }
    if (cantPenetracionArmadura != 0) { unidad.penetracionArmaduraPlano -= cantPenetracionArmadura; if (unidad.penetracionArmaduraPlano < 0) { unidad.penetracionArmaduraPlano = 0; } }

    if (cantReduccionDanioRecibidoPorcentaje != 0)
    {
        unidad.reduccionDanioRecibidoPorcentaje -= cantReduccionDanioRecibidoPorcentaje;
        unidad.reduccionDanioRecibidoPorcentaje = Mathf.Clamp(unidad.reduccionDanioRecibidoPorcentaje, 0, 95);
    }
    if (cantReduccionDanioCriticoRecibidoPorcentaje != 0)
    {
        unidad.reduccionDanioCriticoRecibidoPorcentaje -= cantReduccionDanioCriticoRecibidoPorcentaje;
        unidad.reduccionDanioCriticoRecibidoPorcentaje = Mathf.Clamp(unidad.reduccionDanioCriticoRecibidoPorcentaje, 0, 95);
    }
    if (cantAumentoDanioCriticoRecibidoPorcentaje != 0)
    {
        unidad.aumentoDanioCriticoRecibidoPorcentaje -= cantAumentoDanioCriticoRecibidoPorcentaje;
        if (unidad.aumentoDanioCriticoRecibidoPorcentaje < 0) { unidad.aumentoDanioCriticoRecibidoPorcentaje = 0; }
    }
    if (cantResistenciaEstadosPorcentaje != 0)
    {
        unidad.resistenciaEstadosPorcentaje -= cantResistenciaEstadosPorcentaje;
        unidad.resistenciaEstadosPorcentaje = Mathf.Clamp(unidad.resistenciaEstadosPorcentaje, 0, 100);
    }
    if (cantResistenciaMagicaPorcentaje != 0)
    {
        unidad.resistenciaMagicaPorcentaje -= cantResistenciaMagicaPorcentaje;
        unidad.resistenciaMagicaPorcentaje = Mathf.Clamp(unidad.resistenciaMagicaPorcentaje, 0, 100);
    }
    if (cantEspinasDanioPlano != 0)
    {
        unidad.espinasDanioPlano -= cantEspinasDanioPlano;
        if (unidad.espinasDanioPlano < 0) { unidad.espinasDanioPlano = 0; }
    }
    if (cantEspinasDanioPorcentaje != 0)
    {
        unidad.espinasDanioPorcentaje -= cantEspinasDanioPorcentaje;
        if (unidad.espinasDanioPorcentaje < 0) { unidad.espinasDanioPorcentaje = 0; }
    }
    
    bool quedaOtroBuffConMismoNombre = QuedaOtroBuffConMismoNombre(unidad);
    bool suprimirPorInicioCombate = (BattleManager.Instance != null && BattleManager.Instance.silenciarLogCombate);
    bool suprimirTextoFinBuff = !string.IsNullOrEmpty(buffNombre) && buffNombre.StartsWith("Vista Lejana");
    if (!quedaOtroBuffConMismoNombre && !suprimeTextoFlotante && !suprimirTextoFinBuff && (!suprimirPorInicioCombate || forzarTextoFlotanteInicioCombate))
    {
        unidad.GenerarTextoFlotante("<s>" + TraducirSeguro(buffNombre) + "</s>", Color.cyan, FloatingTextContext.BuffEnd);
    }

    string nombreUnidadLog = TraducirSeguro(unidad != null ? unidad.uNombre : null);
    string sBuff = nombreUnidadLog + TraducirSeguro(" ya no tiene ") + TraducirSeguro(buffNombre) + ".";

    if(boolfDebufftBuff)
    {
        sBuff = $"<color=#06b897>{sBuff}</color>";
    }
    else
    {
        sBuff = $"<color=#b83406>{sBuff}</color>";
    }


    if(CustomEffectInicioTurnoID == 1 && unidadOrigen != null)
    { //Al remover buff, fuego fatuo encarnando a la unidad se vuelve a ver
       GameObject imagenUnidad = unidadOrigen.ObtenerImagenUnidadGO();
       if (imagenUnidad != null)
       {
         imagenUnidad.SetActive(true);
       }
    }
    
    if (!quedaOtroBuffConMismoNombre && !suprimeLogCombate && BattleManager.Instance != null)
    {
        BattleManager.Instance.EscribirLog(CombatLogFormatter.EventoBuff(sBuff, boolfDebufftBuff));
    }
    if (!quedaOtroBuffConMismoNombre)
    {
        RuntimeAnalytics.TrackCombatBuff("removed", buffNombre, boolfDebufftBuff, unidad);
    }
    // Si se remueve "Acumulando" del Canalizador, liberar la pose fija de habilidad
    if (buffNombre == "Acumulando" && unidad is ClaseCanalizador)
    {
        var poseCtrl = unidad.GetComponent<UnidadPoseController>();
        if (poseCtrl != null) { poseCtrl.ExitPoseHold(); }
    }
    if (buffNombre == "En Garde" && unidad is ClaseDuelista duelista)
    {
        duelista.NotificarFinEnGarde();
    }
    Destroy(this);

    // Repite el mismo patrón para otros atributos si es necesario...

    
}

private bool QuedaOtroBuffConMismoNombre(Unidad unidad)
{
    if (unidad == null || string.IsNullOrEmpty(buffNombre))
    {
        return false;
    }

    Buff[] buffs = unidad.GetComponents<Buff>();
    foreach (Buff buff in buffs)
    {
        if (buff != null && !buff.RemocionAplicada && !ReferenceEquals(buff, this) && buff.buffNombre == buffNombre)
        {
            return true;
        }
    }

    return false;
}
  
//Efectos custom
public int CustomEffectInicioTurnoID;
public Unidad unidadOrigen;
public bool seConsumeAlRecibirAtaque;

public void activarCustomEffectInicioTurno()
{ //Efectos propios de un buff con efectos custom, que se llaman al iniciar el turno.
Unidad scEstaUnidad =  gameObject.GetComponent<Unidad>();

    if(CustomEffectInicioTurnoID == 1) //Encarnación Fuego Fatuo
    {
            scEstaUnidad.EstablecerAPActualA(0);
      BattleManager.Instance.scUIContadorAP.ActualizarAPCirculos();
      scEstaUnidad.RecibirDanio(4,4,false,unidadOrigen);
      scEstaUnidad.RecibirDanio(4,9,false,unidadOrigen);
      unidadOrigen.RecibirCuracion(4, false);
    }
    else if(CustomEffectInicioTurnoID == 2) //Dura hasta el inicio del turno posterior a uno ya jugado (Alabardero: Coordinar)
    {
      if (DuracionBuffRondas > 0 && DuracionBuffRondas <= 2 && scEstaUnidad != null)
      {
        RemoverBuff(scEstaUnidad);
      }
    }
}

public void activarCustomEffectAlRecibirAtaque()
{
    if (!seConsumeAlRecibirAtaque)
    {
        return;
    }

    Unidad scEstaUnidad = gameObject.GetComponent<Unidad>();
    if (scEstaUnidad != null)
    {
        suprimeTextoFlotante = true;
        suprimeLogCombate = true;
        RemoverBuff(scEstaUnidad);
    }
}

}



