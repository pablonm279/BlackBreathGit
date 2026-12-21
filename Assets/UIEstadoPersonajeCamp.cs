using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class UIEstadoPersonajeCamp : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
  public enum TipoEstadoCampania
  {
    Herido = 0,
    Corrupto = 1,
    Enfermo = 2,
    BajaMoral = 3,
    AltaMoral = 4,
    Fatigado = 5,
    Bendecido = 6,
    Avergonzado = 7,
    Angustiado = 8,
    MalditoKaleTav = 9,
    HeridaGrave = 10,
    Moribundo = 11,
    EnCamilla = 12,
    Cicatrices = 13,
    Resaca = 14
  }

  // Herido (= Herida Leve), Grave, Moribundo, Camilla y Cicatrices: si el campo queda vacio se carga de Resources/Imagenes/<id>, y si no existe, el de Herido.
  [Header("Heridas (opcionales, ver comentario)")]
  [SerializeField] private Sprite spriteHeridaLeve;
  [SerializeField] private Sprite spriteHeridaGrave;
  [SerializeField] private Sprite spriteMoribundo;
  [SerializeField] private Sprite spriteEnCamilla;
  [SerializeField] private Sprite spriteCicatriz;

  [SerializeField] private Image iconoEstado;
  [Header("Sprites por estado")]
  [SerializeField] private Sprite spriteHerido;
  [SerializeField] private Sprite spriteCorrupto;
  [SerializeField] private Sprite spriteEnfermo;
  [SerializeField] private Sprite spriteBajaMoral;
  [SerializeField] private Sprite spriteAltaMoral;
  [SerializeField] private Sprite spriteFatigado;
  [SerializeField] private Sprite spriteBendecido;
  [SerializeField] private Sprite spriteAvergonzado;
  [SerializeField] private Sprite spriteAngustiado; // si queda vacio usa el de Baja Moral
  [SerializeField] private Sprite spriteMalditoKaleTav; // si queda vacio usa Resources/Imagenes/camp_maldicion_kaletav, y si no, el de Baja Moral
  [SerializeField] private TipoEstadoCampania tipoEstado;
  [TextArea(2, 6)] [SerializeField] private string tooltipActual;
  private static Sprite moralBajaCampania, moralAltaCampania;
  private Outline resplandorExterior;
  private Outline resplandorInterior;

  internal string TextoLibro => tooltipActual ?? string.Empty;
  internal Sprite IconoLibro => iconoEstado ? iconoEstado.sprite : null;
  private void Awake()
  {
    AsegurarReferencias();
  }

  public void Representar(TipoEstadoCampania tipo, Personaje personaje, bool usarMoralCampania = true)
  {
    AsegurarReferencias();
    tipoEstado = tipo;
    tooltipActual = ConstruirTooltip(tipo, personaje, out _);

    if (iconoEstado != null)
    {
      Sprite sprite = ObtenerSprite(tipo, usarMoralCampania);
      iconoEstado.sprite = sprite;
      iconoEstado.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.2f);
      iconoEstado.preserveAspect = true;
      iconoEstado.raycastTarget = true;
    }

    gameObject.name = ObtenerIdEstado(tipo);
  }

  public void Hover()
  {
    MostrarTooltip();
  }

  internal void ResaltarHerida(bool resaltar)
  {
    if (resaltar && resplandorExterior == null && iconoEstado != null)
    {
      resplandorExterior = CrearResplandorHerida(new Color32(255, 76, 52, 55), 4f);
      resplandorInterior = CrearResplandorHerida(new Color32(255, 154, 100, 155), 1.5f);
    }

    if (resplandorExterior != null)
    {
      resplandorExterior.enabled = resaltar;
      resplandorInterior.enabled = resaltar;
    }
  }

  private Outline CrearResplandorHerida(Color color, float distancia)
  {
    Outline efecto = iconoEstado.gameObject.AddComponent<Outline>();
    efecto.effectColor = color;
    efecto.effectDistance = new Vector2(distancia, distancia);
    return efecto;
  }

  public void Hover(BaseEventData _eventData)
  {
    MostrarTooltip();
  }

  public void MouseExit()
  {
    OcultarTooltip();
  }

  public void MouseExit(BaseEventData _eventData)
  {
    OcultarTooltip();
  }

  public void OnPointerEnter(PointerEventData eventData)
  {
    MostrarTooltip();
  }

  public void OnPointerExit(PointerEventData eventData)
  {
    OcultarTooltip();
  }

  private void OnDisable()
  {
    OcultarTooltip();
  }

  private void AsegurarReferencias()
  {
    if (iconoEstado == null)
    {
      iconoEstado = GetComponent<Image>();
    }
  }

  private void MostrarTooltip()
  {
    if (TooltipStats.Instance == null || string.IsNullOrWhiteSpace(tooltipActual))
    {
      return;
    }

    TooltipStats.Instance.Mostrar(this, tooltipActual, EntradaPuntero.Posicion, estadoPersonaje: true);
  }

  private void OcultarTooltip()
  {
    if (TooltipStats.Instance != null)
    {
      TooltipStats.Instance.OcultarDe(this);
    }
  }

  internal static string ConstruirTooltip(TipoEstadoCampania tipo, Personaje personaje, out string nombre)
  {
    string descripcion;
    string detalle = string.Empty;

    switch (tipo)
    {
      case TipoEstadoCampania.Herido:
        nombre = TextoPorIdioma("Herida Leve", "Light Wound", "Ferida Leve", "轻伤");
        descripcion = HeridasManualTexto.Efectos(GravedadHeridaCampania.Leve) + ". " + TextoPorIdioma(
          "Se cura con el tiempo, m\u00e1s r\u00e1pido en camilla.",
          "Heals over time, faster on a stretcher.",
          "Sara com o tempo, mais r\u00e1pido na maca.",
          "\u968f\u65f6\u95f4\u6062\u590d\uff0c\u4f7f\u7528\u62c5\u67b6\u65f6\u66f4\u5feb\u3002");
        detalle = ConstruirDetalleHerida(personaje);
        break;

      case TipoEstadoCampania.HeridaGrave:
        nombre = TextoPorIdioma("Herida Grave", "Severe Wound", "Ferida Grave", "重伤");
        descripcion = HeridasManualTexto.Efectos(GravedadHeridaCampania.Grave) + ". " + TextoPorIdioma(
          "Se cura con el tiempo, m\u00e1s r\u00e1pido en camilla.",
          "Heals over time, faster on a stretcher.",
          "Sara com o tempo, mais r\u00e1pido na maca.",
          "\u968f\u65f6\u95f4\u6062\u590d\uff0c\u4f7f\u7528\u62c5\u67b6\u65f6\u66f4\u5feb\u3002");
        detalle = ConstruirDetalleHerida(personaje);
        break;

      case TipoEstadoCampania.Moribundo:
        nombre = TextoPorIdioma("Moribundo", "Dying", "Moribundo", "濒死");
        descripcion = TextoPorIdioma(
          "No puede combatir ni hacer actividades. Necesita una camilla de los Curanderos o morirá. En camilla se estabiliza y pasa a Herida Grave.",
          "Cannot fight or do activities. Needs a Healers' stretcher or will die. On a stretcher they stabilize into a Severe Wound.",
          "Não pode lutar nem fazer atividades. Precisa de uma maca dos Curandeiros ou morrerá. Na maca se estabiliza e passa a Ferida Grave.",
          "无法战斗或进行活动。需要医者的担架，否则将会死去。躺上担架后会稳定下来，转为重伤。");
        if (personaje != null)
        {
          detalle = personaje.EstaEnCamilla
            ? "\n" + TextoPorIdioma("Se estabiliza en: ", "Stabilizes in: ", "Estabiliza em: ", "稳定所需时间：")
              + FormatearHoras(SistemaHeridasCampania.HorasRealesRestantesHerida(personaje))
            : "\n<color=#E05A4F>" + TextoPorIdioma("Muere en: ", "Dies in: ", "Morre em: ", "死亡倒计时：")
              + FormatearHoras(personaje.HorasLimiteMoribundo) + "</color>";
        }
        break;

      case TipoEstadoCampania.EnCamilla:
        nombre = TextoPorIdioma("En camilla", "On a stretcher", "Na maca", "卧于担架");
        descripcion = TextoPorIdioma(
          "Lo atiende el Séquito de Curanderos.",
          "Tended by the Healers' Retinue.",
          "Cuidado pelo Séquito de Curandeiros.",
          "由医者随从照料。") + "\n";
        if (personaje != null)
        {
          // Horas de reloj al ritmo actual (camilla x2 +5% por tier, cicatrices); si esta Moribundo, hasta estabilizarse.
          string horasCamilla = FormatearHoras(SistemaHeridasCampania.HorasRealesRestantesHerida(personaje));
          descripcion += personaje.EstaMoribundo
            ? TextoPorIdioma("Se estabiliza en " + horasCamilla + ". ", "Stabilizes in " + horasCamilla + ". ",
                "Estabiliza em " + horasCamilla + ". ", horasCamilla + "后稳定。")
            : TextoPorIdioma("Faltan " + horasCamilla + ". ", horasCamilla + " left. ",
                "Faltam " + horasCamilla + ". ", "剩余" + horasCamilla + "。");
        }
        descripcion += TextoPorIdioma(
          "No puede actuar hasta curarse o ser retirado.",
          "Can't act until healed or removed.",
          "Não pode agir até sarar ou ser retirado.",
          "痊愈或撤下前无法行动。");
        break;

      case TipoEstadoCampania.Cicatrices:
        int cicatrices = personaje != null ? personaje.Camp_Cicatrices : 0;
        nombre = TextoPorIdioma("Cicatrices: ", "Scars: ", "Cicatrizes: ", "伤疤：") + cicatrices;
        descripcion = TextoPorIdioma(
          "Se gana una cada vez que cae en combate. Cada una suma +3 a la DC de la tirada de Gravedad al caer y hace un 10% más lenta su curación de Vida y de heridas. Un Ungüento Cicatrizante quita una.",
          "Gained each time they fall in battle. Each adds +3 to the Severity roll DC when falling and makes their Health and wound healing 10% slower. A Scar Salve removes one.",
          "Ganha uma cada vez que cai em combate. Cada uma soma +3 à DC da rolagem de Gravidade ao cair e deixa sua cura de Vida e de feridas 10% mais lenta. Um Unguento Cicatrizante remove uma.",
          "每次在战斗中倒下都会留下一道。每道伤疤使倒下时伤势严重度检定的 DC +3，并使生命与伤势恢复速度降低10%。祛疤药膏可移除一道。");
        break;

      case TipoEstadoCampania.Corrupto:
        nombre = TextoPorIdioma("Corrupto", "Corrupted", "Corrompido", "腐化");
        descripcion = TextoPorIdioma(
          "Recibe daño adicional de enemigos Corrompidos. Si un Corrompido lo deja fuera de combate, muere.",
          "Takes extra damage from Corrupted enemies. If a Corrupted enemy defeats them, they die.",
          "Recebe dano extra de inimigos Corrompidos. Se um Corrompido o derrotar, ele morre.",
          "受到腐化敌人的额外伤害。若被腐化者击倒，则死亡。");
        break;

      case TipoEstadoCampania.Enfermo:
        nombre = TextoPorIdioma("Enfermo", "Sick", "Doente", "患病");
        descripcion = TextoPorIdioma(
          "En batalla: -3 TS Fortaleza, -15% daño y -1 PA máximo.",
          "In battle: -3 Fortitude Save, -15% damage and -1 max AP.",
          "Em batalha: -3 TS Fortaleza, -15% dano e -1 PA máximo.",
          "战斗中：坚韧豁免 -3，伤害 -15%，最大行动点 -1。");
        if (personaje != null && personaje.EstaEnfermo())
        {
          detalle = ConstruirDetalleDuracion(personaje.ObtenerHorasRestantesEnfermo());
        }
        break;

      case TipoEstadoCampania.Resaca:
        nombre = TextoPorIdioma("Resaca", "Hangover", "Ressaca", "宿醉");
        descripcion = TextoPorIdioma(
          "−2 Iniciativa, −1 Defensa y −3 TS Mental.",
          "−2 Initiative, −1 Defense and −3 Mental Save.",
          "−2 Iniciativa, −1 Defesa e −3 TR Mental.",
          "先攻 −2，防御 −1，精神豁免 −3。");
        if (personaje != null) detalle = ConstruirDetalleDuracion(personaje.horasResaca);
        break;
      case TipoEstadoCampania.BajaMoral:
        nombre = TextoPorIdioma("Baja Moral", "Low Morale", "Moral Baixa", "士气低落");
        descripcion = TextoPorIdioma(
          "En batalla: -3 TS Mental, -1 Defensa, -1 Ataque y -2 Valentía.",
          "In battle: -3 Mental Save, -1 Defense, -1 Attack and -2 Valour.",
          "Em batalha: -3 TS Mental, -1 Defesa, -1 Ataque e -2 Valentia.",
          "战斗中：心智豁免 -3，防御 -1，攻击 -1，勇气 -2。");
        if (personaje != null)
        {
          detalle = ConstruirDetalleDuracion(personaje.ObtenerHorasRestantesMoral());
        }
        break;

      case TipoEstadoCampania.AltaMoral:
        nombre = TextoPorIdioma("Alta Moral", "High Morale", "Moral Alta", "士气高涨");
        descripcion = TextoPorIdioma(
          "En batalla: +2 TS Mental, +1 Ataque y +2 Valentía.",
          "In battle: +2 Mental Save, +1 Attack and +2 Valour.",
          "Em batalha: +2 TS Mental, +1 Ataque e +2 Valentia.",
          "战斗中：心智豁免 +2，攻击 +1，勇气 +2。");
        if (personaje != null)
        {
          detalle = ConstruirDetalleDuracion(personaje.ObtenerHorasRestantesMoral());
        }
        break;

      case TipoEstadoCampania.Fatigado:
        nombre = TextoPorIdioma("Fatigado", "Fatigued", "Fatigado", "疲劳");
        descripcion = TextoPorIdioma(
          "-1 Atributos. Se limpia al acampar.",
          "-1 Attributes. Removed by camping.",
          "-1 Atributos. É removido ao descansar.",
          "-1 属性。扎营时消除。");
        break;

      case TipoEstadoCampania.Bendecido:
        nombre = TextoPorIdioma("Bendecido", "Blessed", "Abençoado", "祝福");
        descripcion = TextoPorIdioma(
          "En batalla: +3 a todas las TS y +25% Resistencia Necrótica.",
          "In battle: +3 to all Saves and +25% Necrotic Resistance.",
          "Em batalha: +3 em todos os TS e +25% Resistência Necrótica.",
          "战斗中：所有豁免 +3，死灵抗性 +25%。");
        if (personaje != null && personaje.EstaBendecido())
        {
          detalle = ConstruirDetalleDuracion(personaje.ObtenerHorasRestantesBendecido());
        }
        break;

      case TipoEstadoCampania.Avergonzado:
        nombre = TextoPorIdioma("Avergonzado", "Ashamed", "Envergonhado", "羞愧");
        descripcion = TextoPorIdioma(
          "En batalla: -2 TS Mental y -2 Val.",
          "In battle: -2 Mental Save and -2 Valour.",
          "Em batalha: -2 TS Mental e -2 Valentia.",
          "战斗中：心智豁免 -2，勇气 -2。");
        break;

      case TipoEstadoCampania.Angustiado:
        string caido = ObituarioHomenajes.ObtenerCaidoQueAngustia(personaje)?.nombre ?? string.Empty;
        nombre = TextoPorIdioma("Angustiado por " + caido, "Grieving " + caido, "Angustiado por " + caido, "为" + caido + "悲恸");
        descripcion = TextoPorIdioma(
          "-2 a todas las TS. Solo acepta Descansar o Guardia. Se cura al rendirle homenaje durante un descanso (desde el Obituario).",
          "-2 to all Saves. Will only Rest or keep Watch. Cured by paying tribute during a rest (from the Obituary).",
          "-2 em todos os TS. Só aceita Descansar ou Vigiar. É curado ao prestar homenagem durante um descanso (pelo Obituário).",
          "所有豁免 -2。只愿意休息或守夜。在休整时（于讣告中）举行悼念即可消除。");
        break;

      case TipoEstadoCampania.MalditoKaleTav:
        nombre = TextoPorIdioma("Maldición Kale'Tav", "Kale'Tav Curse", "Maldição Kale'Tav", "凯尔塔夫诅咒");
        descripcion = TextoPorIdioma(
          "-15% curación. En batalla: -1 Defensa y -1 a todas las TS. Se rompe al interrumpir un ritual o al dejar el Paso.",
          "-15% healing. In battle: -1 Defense and -1 to all Saves. Broken by interrupting a ritual or leaving the Pass.",
          "-15% cura. Em batalha: -1 Defesa e -1 em todos os TS. É quebrada ao interromper um ritual ou deixar o Passo.",
          "治疗 -15%。战斗中：防御 -1，所有豁免 -1。打断一场仪式或离开山口即可破除。");
        break;

      default:
        nombre = tipo.ToString();
        descripcion = string.Empty;
        break;
    }

    return "<b>" + nombre + "</b>\n" + descripcion + detalle;
  }

  private static string ObtenerIdEstado(TipoEstadoCampania tipo)
  {
    switch (tipo)
    {
      case TipoEstadoCampania.Herido: return "camp_herido";
      case TipoEstadoCampania.Corrupto: return "camp_corrupto";
      case TipoEstadoCampania.Enfermo: return "camp_enfermo";
      case TipoEstadoCampania.Resaca: return "camp_resaca";
      case TipoEstadoCampania.BajaMoral: return "camp_baja_moral";
      case TipoEstadoCampania.AltaMoral: return "camp_alta_moral";
      case TipoEstadoCampania.Fatigado: return "camp_fatigado";
      case TipoEstadoCampania.Bendecido: return "camp_bendecido";
      case TipoEstadoCampania.Avergonzado: return "camp_avergonzado";
      case TipoEstadoCampania.Angustiado: return "camp_angustiado";
      case TipoEstadoCampania.MalditoKaleTav: return "camp_maldicion_kaletav";
      case TipoEstadoCampania.HeridaGrave: return "camp_herida_grave";
      case TipoEstadoCampania.Moribundo: return "camp_moribundo";
      case TipoEstadoCampania.EnCamilla: return "camp_camilla";
      case TipoEstadoCampania.Cicatrices: return "camp_cicatriz";
      default: return "camp_estado";
    }
  }

  private static string ConstruirDetalleHerida(Personaje personaje)
  {
    if (personaje == null)
    {
      return string.Empty;
    }

    return "\n" + TextoPorIdioma("Curación restante: ", "Healing remaining: ", "Cura restante: ", "剩余痊愈时间：")
      + FormatearHoras(SistemaHeridasCampania.HorasRealesRestantesHerida(personaje));
  }

  private static string FormatearHoras(float horas)
  {
    return CampaignManager.Instance != null
      ? CampaignManager.Instance.FormatearDuracionHoras(horas, true)
      : Mathf.CeilToInt(Mathf.Max(0f, horas)) + " h";
  }

  // Sprite de heridas: campo del inspector, si no Resources/Imagenes/<id>, si no el de Herido.
  private Sprite SpriteHerida(ref Sprite campo, string recurso)
  {
    if (campo == null) { campo = Resources.Load<Sprite>("Imagenes/" + recurso); }
    return campo != null ? campo : spriteHerido;
  }

  private static string ConstruirDetalleDuracion(float horas)
  {
    string duracion = CampaignManager.Instance != null
      ? CampaignManager.Instance.FormatearDuracionHoras(horas, true)
      : Mathf.CeilToInt(Mathf.Max(0f, horas)) + " h";
    return "\n" + TextoPorIdioma("Duración restante: ", "Remaining duration: ", "Duração restante: ", "剩余持续时间：") + duracion;
  }

  private Sprite ObtenerSprite(TipoEstadoCampania tipo, bool usarMoralCampania)
  {
    switch (tipo)
    {
      case TipoEstadoCampania.Herido: return SpriteHerida(ref spriteHeridaLeve, "camp_herida_leve");
      case TipoEstadoCampania.HeridaGrave: return SpriteHerida(ref spriteHeridaGrave, "camp_herida_grave");
      case TipoEstadoCampania.Moribundo: return SpriteHerida(ref spriteMoribundo, "camp_moribundo");
      case TipoEstadoCampania.EnCamilla: return SpriteHerida(ref spriteEnCamilla, "camp_camilla");
      case TipoEstadoCampania.Cicatrices: return SpriteHerida(ref spriteCicatriz, "camp_cicatriz");
      case TipoEstadoCampania.Corrupto: return spriteCorrupto;
      case TipoEstadoCampania.Enfermo: return spriteEnfermo;
      case TipoEstadoCampania.Resaca: return Resources.Load<Sprite>("Imagenes/Estadocamp_resaca");
      case TipoEstadoCampania.BajaMoral:
        if (!usarMoralCampania) return spriteBajaMoral;
        if (!moralBajaCampania) moralBajaCampania = Resources.Load<Sprite>("Imagenes/camp_moral_baja_naranja");
        return moralBajaCampania != null ? moralBajaCampania : spriteBajaMoral;
      case TipoEstadoCampania.AltaMoral:
        if (!usarMoralCampania) return spriteAltaMoral;
        if (!moralAltaCampania) moralAltaCampania = Resources.Load<Sprite>("Imagenes/camp_moral_alta_celeste");
        return moralAltaCampania != null ? moralAltaCampania : spriteAltaMoral;
      case TipoEstadoCampania.Fatigado: return spriteFatigado;
      case TipoEstadoCampania.Bendecido: return spriteBendecido;
      case TipoEstadoCampania.Avergonzado: return spriteAvergonzado;
      case TipoEstadoCampania.Angustiado: return spriteAngustiado != null ? spriteAngustiado : spriteBajaMoral;
      case TipoEstadoCampania.MalditoKaleTav:
        if (spriteMalditoKaleTav == null) { spriteMalditoKaleTav = Resources.Load<Sprite>("Imagenes/camp_maldicion_kaletav"); }
        return spriteMalditoKaleTav != null ? spriteMalditoKaleTav : spriteBajaMoral;
      default: return null;
    }
  }

  private static string TextoPorIdioma(string textoEs, string textoEn, string textoPt, string textoZh = null)
  {
    if (TRADU.i == null)
    {
      return textoEs;
    }

    if (TRADU.i.nIdioma == TRADU.IdiomaIngles)
    {
      return textoEn;
    }

    if (TRADU.i.nIdioma == TRADU.IdiomaPortugues)
    {
      return textoPt;
    }

    if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
    {
      return textoZh ?? textoEn;
    }

    return textoEs;
  }
}
