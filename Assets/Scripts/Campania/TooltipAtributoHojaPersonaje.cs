using UnityEngine;
using UnityEngine.EventSystems;
using System.Text.RegularExpressions;
using TMPro;
using static BitacoraTextos;

[DisallowMultipleComponent]
public class TooltipAtributoHojaPersonaje : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
{
  private const string LinkPenalizacionHerida = "herida";
  internal static string SufijoPenalizacionHerida(int ajuste) => " <link=\"" + LinkPenalizacionHerida
    + "\"><size=80%><color=#F0766B>" + ajuste + "</color></size></link>";

  private TextMeshProUGUI textoAtributo;
  private UIEstadoPersonajeCamp iconoHerida;
  private bool sobrePenalizacionHerida;

  public enum TipoAtributo
  {
    Fuerza = 1,
    Agilidad = 2,
    Poder = 3,
    Iniciativa = 4,
    PA = 5,
    Valentia = 6,
    Armadura = 7,
    Defensa = 8,
    TSReflejos = 9,
    TSFortaleza = 10,
    TSMental = 11,
    ResFuego = 12,
    ResRayo = 13,
    ResHielo = 14,
    ResArcano = 15,
    ResAcido = 16,
    ResNecro = 17,
    ResDivino = 18,
    Vida = 19,
    Personalizado = 99
  }

  [Header("Configuracion")]
  public TipoAtributo atributo = TipoAtributo.Fuerza;
  [TextArea(3, 8)] public string textoPersonalizadoES = "";
  [TextArea(3, 8)] public string textoPersonalizadoEN = "";
  [TextArea(3, 8)] public string textoPersonalizadoPT = "";
  public bool usarPosicionMouse = true;

  public void Hover(int estado)
  {
    if (estado == 1) { MostrarTooltip(); }
    else { OcultarTooltip(); }
  }

  public void MostrarTooltip()
  {
    if (TooltipStats.Instance == null)
    {
      return;
    }

    string texto = ObtenerTextoTooltip();
    if (string.IsNullOrWhiteSpace(texto))
    {
      return;
    }

    Vector3 posicion = usarPosicionMouse ? EntradaPuntero.Posicion : transform.position;
    TooltipStats.Instance.Mostrar(this, texto, posicion);
  }

 

  public void MostrarTooltip(BaseEventData _eventData)
  {
    if (_eventData is PointerEventData puntero && PunteroSobrePenalizacionHerida(puntero))
    {
      ResaltarPenalizacionHerida(true);
      return;
    }

    MostrarTooltip();
  }

  internal void VincularPenalizacionHerida(TextMeshProUGUI texto, UIEstadoPersonajeCamp icono)
  {
    ResaltarPenalizacionHerida(false);
    textoAtributo = texto;
    iconoHerida = icono;
  }

  public void OnPointerMove(PointerEventData eventData)
  {
    bool sobrePenalizacion = PunteroSobrePenalizacionHerida(eventData);
    if (sobrePenalizacion == sobrePenalizacionHerida)
    {
      return;
    }

    ResaltarPenalizacionHerida(sobrePenalizacion);
    if (sobrePenalizacion) { OcultarTooltip(); }
    else { MostrarTooltip(); }
  }

  public void OnPointerExit(PointerEventData eventData) => LimpiarHover();

  private void OnDisable() => LimpiarHover();

  private void LimpiarHover()
  {
    ResaltarPenalizacionHerida(false);
    OcultarTooltip();
  }

  private bool PunteroSobrePenalizacionHerida(PointerEventData puntero)
  {
    if (iconoHerida == null)
    {
      return false;
    }

    int indice = TMP_TextUtilities.FindIntersectingLink(textoAtributo, puntero.position, puntero.enterEventCamera);
    return indice >= 0 && textoAtributo.textInfo.linkInfo[indice].GetLinkID() == LinkPenalizacionHerida;
  }

  private void ResaltarPenalizacionHerida(bool resaltar)
  {
    if (sobrePenalizacionHerida == resaltar)
    {
      return;
    }

    sobrePenalizacionHerida = resaltar;
    if (iconoHerida != null)
    {
      iconoHerida.ResaltarHerida(resaltar);
    }
  }

  public void OcultarTooltip()
  {
    if (TooltipStats.Instance == null)
    {
      return;
    }

    TooltipStats.Instance.OcultarDe(this);
  }

  public void OcultarTooltip(BaseEventData _eventData)
  {
    OcultarTooltip();
  }

  internal string ObtenerTextoTooltip()
  {
    bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
    bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaPortugues;
    bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;

    if (atributo == TipoAtributo.Personalizado)
    {
      return ObtenerTextoPersonalizado(esIngles, esPortugues, esChino);
    }

    string descripcion = ObtenerTextoAtributo(esIngles, esPortugues, esChino);
    string titulo = atributo switch
    {
      TipoAtributo.Fuerza => T("Fuerza", "Strength", "Força", "力量"),
      TipoAtributo.Agilidad => T("Agilidad", "Agility", "Agilidade", "敏捷"),
      TipoAtributo.Poder => T("Poder", "Power", "Poder", "威力"),
      TipoAtributo.Iniciativa => T("Iniciativa", "Initiative", "Iniciativa", "先攻"),
      TipoAtributo.PA => T("Puntos de acción", "Action points", "Pontos de ação", "行动点"),
      TipoAtributo.Valentia => T("Valentía", "Valour", "Valentia", "勇气"),
      TipoAtributo.Armadura => T("Armadura", "Armor", "Armadura", "护甲"),
      TipoAtributo.Defensa => T("Defensa", "Defense", "Defesa", "防御"),
      TipoAtributo.TSReflejos => T("Reflejos", "Reflex", "Reflexos", "反射"),
      TipoAtributo.TSFortaleza => T("Fortaleza", "Fortitude", "Fortitude", "强韧"),
      TipoAtributo.TSMental => T("Mental", "Mental", "Mental", "心智"),
      TipoAtributo.ResFuego => T("Resistencia al fuego", "Fire resistance", "Resistência ao fogo", "火焰抗性"),
      TipoAtributo.ResRayo => T("Resistencia al rayo", "Lightning resistance", "Resistência ao raio", "闪电抗性"),
      TipoAtributo.ResHielo => T("Resistencia al frío", "Cold resistance", "Resistência ao frio", "冰霜抗性"),
      TipoAtributo.ResArcano => T("Resistencia arcana", "Arcane resistance", "Resistência arcana", "奥术抗性"),
      TipoAtributo.ResAcido => T("Resistencia al ácido", "Acid resistance", "Resistência ao ácido", "酸性抗性"),
      TipoAtributo.ResNecro => T("Resistencia necrótica", "Necrotic resistance", "Resistência necrótica", "死灵抗性"),
      TipoAtributo.ResDivino => T("Resistencia divina", "Divine resistance", "Resistência divina", "神圣抗性"),
      TipoAtributo.Vida => T("Vida", "Life", "Vida", "生命值"),
      _ => null
    };
    return titulo == null ? descripcion : "<b>" + titulo + "</b>\n" + descripcion;
  }

  public void MostrarTooltipNivelInterno()
  {
   
    if (TooltipStats.Instance == null || CampaignManager.Instance == null || CampaignManager.Instance.scMenuPersonajes == null) return;
    Personaje personaje = CampaignManager.Instance.scMenuPersonajes.pSel;
    if (personaje == null) return;
    string texto = ObtenerTextoNivel(personaje);
    if (string.IsNullOrWhiteSpace(texto))
    {
      return;
    }

    Vector3 posicion = usarPosicionMouse ? EntradaPuntero.Posicion : transform.position;
    TooltipStats.Instance.Mostrar(this, texto, posicion);
  }

  string ObtenerTextoNivel(Personaje personaje)
  {
    int nivel = Mathf.Max(1, Mathf.RoundToInt(personaje.fNivelActual));
    int experienciaActual = Mathf.Max(0, Mathf.FloorToInt(personaje.fExperienciaActual));
    int experienciaNecesaria = Mathf.Max(1, Mathf.CeilToInt(personaje.ObtenerExperienciaNecesariaParaProximoNivel()));

    int restante = Mathf.Max(0, experienciaNecesaria - experienciaActual);
    return "<b>" + T("Nivel ", "Level ", "Nível ", "等级 ") + nivel + "</b>\n"
      + T("Experiencia", "Experience", "Experiência", "经验") + "  " + experienciaActual + " / " + experienciaNecesaria
      + "\n" + string.Format(T("{0} EXP hasta el próximo nivel.", "{0} EXP to the next level.",
        "{0} EXP até o próximo nível.", "距离升级还需 {0} 点经验。"), restante);
  }

  string ObtenerTextoPersonalizado(bool esIngles, bool esPortugues, bool esChino = false)
  {
    if (esChino)
    {
      string textoBaseZh = !string.IsNullOrWhiteSpace(textoPersonalizadoES)
        ? textoPersonalizadoES
        : textoPersonalizadoEN;
      return ChineseLocalization.GetDisplayText(textoBaseZh,
        !string.IsNullOrWhiteSpace(textoPersonalizadoEN) ? textoPersonalizadoEN : textoBaseZh);
    }

    if (esIngles)
    {
      return string.IsNullOrWhiteSpace(textoPersonalizadoEN) ? textoPersonalizadoES : textoPersonalizadoEN;
    }

    if (esPortugues)
    {
      if (!string.IsNullOrWhiteSpace(textoPersonalizadoPT))
      {
        return textoPersonalizadoPT;
      }

      string textoBase = !string.IsNullOrWhiteSpace(textoPersonalizadoES)
        ? textoPersonalizadoES
        : textoPersonalizadoEN;

      return TraducirPersonalizadoAPortugues(textoBase);
    }

    return textoPersonalizadoES;
  }

  string ObtenerTextoAtributo(bool esIngles, bool esPortugues, bool esChino = false)
  {
    switch (atributo)
    {
      case TipoAtributo.Fuerza:
        return esIngles
          ? "Determines Attack and Damage for melee abilities and increases maximum HP."
          : esPortugues
            ? "Determina o Ataque e o Dano das habilidades corpo a corpo e aumenta a Vida máxima."
            : esChino
              ? "决定近战技能的攻击和伤害，并提高生命上限。"
              : "Determina el Ataque y el Daño de las habilidades cuerpo a cuerpo. También aumenta la Vida máxima.";
      case TipoAtributo.Agilidad:
        return esIngles
          ? "Determines Attack and Damage for ranged abilities and increases Initiative."
          : esPortugues
            ? "Determina o Ataque e o Dano das habilidades à distância e aumenta a Iniciativa."
            : esChino
              ? "决定远程技能的攻击和伤害，并提高先攻。"
              : "Determina el Ataque y el Daño de las habilidades a distancia. También aumenta la Iniciativa.";
      case TipoAtributo.Poder:
        return esIngles
          ? "Determines Attack and Damage for magic abilities. Each point of Power gained increases Fire, Ice, Lightning, Acid and Arcane resistance by 5%."
          : esPortugues
            ? "Determina o Ataque e o Dano das habilidades mágicas. Cada ponto de Poder ganho aumenta em 5% a resistência a Fogo, Gelo, Raio, Ácido e dano Arcano."
            : esChino
              ? "决定魔法技能的攻击和伤害。威力每提高1点，火焰、冰霜、闪电、酸性和奥术抗性各提高5%。"
              : "Determina el Ataque y el Daño de las habilidades mágicas. Cada punto de Poder que ganas aumenta un 5% la resistencia al Fuego, al Hielo, al Rayo, al Ácido y al daño Arcano.";
      case TipoAtributo.Iniciativa:
        return esIngles
          ? "Initiative rolls determine turn order at the start of combat."
          : esPortugues
            ? "No início do combate, a rolagem de Iniciativa define a ordem dos turnos."
            : esChino
              ? "战斗开始时，先攻检定决定行动顺序。"
              : "Al comenzar el combate, la tirada de Iniciativa determina el orden de los turnos.";
      case TipoAtributo.PA:
        return esIngles
          ? "Points you can spend each turn to move and use abilities."
          : esPortugues
            ? "Pontos que você pode gastar a cada turno para se mover e usar habilidades."
            : esChino
              ? "每回合可用于移动和施放技能的行动点。"
              : "Puntos que puedes gastar en moverte y usar habilidades cada turno.";
      case TipoAtributo.Valentia:
        return esIngles
          ? "Maximum Valour Points."
          : esPortugues
            ? "Quantidade máxima de Pontos de Valentia."
            : esChino
              ? "最大勇气值。"
              : "Máximo de puntos de Valentía.";
      case TipoAtributo.Armadura:
        return esIngles
          ? "Each point of Armor reduces incoming physical damage by 1."
          : esPortugues
            ? "Cada ponto de Armadura reduz em 1 o dano físico que você recebe."
            : esChino
              ? "每点护甲使你受到的物理伤害减少1点。"
              : "Cada punto de Armadura reduce en 1 el daño físico que recibes.";
      case TipoAtributo.Defensa:
        return esIngles
          ? "Reduces the chance that an attack hits you."
          : esPortugues
            ? "Reduz a chance de um ataque atingir você."
            : esChino
              ? "降低你被攻击命中的几率。"
              : "Reduce la probabilidad de que un ataque te alcance.";
      case TipoAtributo.TSReflejos:
        return esIngles
          ? "Saving Throw against environmental threats."
          : esPortugues
            ? "Teste de Salvaguarda contra ameaças do ambiente."
            : esChino
              ? "对抗环境威胁的豁免检定。"
              : "Tirada de Salvación contra amenazas del entorno.";
      case TipoAtributo.TSFortaleza:
        return esIngles
          ? "Saving throw against physical ailments."
          : esPortugues
            ? "Teste de salvaguarda contra efeitos físicos adversos."
            : esChino
              ? "用于抵抗身体异常状态的豁免检定。"
              : "Tirada de Salvación contra afecciones físicas.";
      case TipoAtributo.TSMental:
        return esIngles
          ? "Saving throw against mental effects."
          : esPortugues
            ? "Teste de salvaguarda contra efeitos mentais."
            : esChino
              ? "用于抵抗精神影响的豁免检定。"
              : "Tirada de Salvación contra efectos mentales.";
      case TipoAtributo.ResFuego:
      case TipoAtributo.ResRayo:
      case TipoAtributo.ResHielo:
      case TipoAtributo.ResArcano:
      case TipoAtributo.ResAcido:
      case TipoAtributo.ResNecro:
      case TipoAtributo.ResDivino:
        return T("Cada punto reduce un 5% el daño que recibes de este tipo (máx. 75%). Por cada punto por debajo de cero, recibes un 5% más de daño.",
          "Each point reduces incoming damage of this type by 5% (up to 75%). Each point below zero increases it by 5%.",
          "Cada ponto reduz em 5% o dano recebido desse tipo (máx. 75%). Cada ponto abaixo de zero aumenta esse dano em 5%.",
          "每点抗性使此类伤害降低5%（最多降低75%）。抗性为负时，每降低1点，此类伤害就增加5%。");
      case TipoAtributo.Vida:
        return esIngles
          ? "Maximum Life points."
          : esPortugues
            ? "Quantidade máxima de Vida."
            : esChino
              ? "最大生命值。"
              : "Cantidad máxima de Vida.";
      default:
        return esChino
          ? (!string.IsNullOrWhiteSpace(textoPersonalizadoEN) ? textoPersonalizadoEN : textoPersonalizadoES)
          : esIngles ? textoPersonalizadoEN : esPortugues ? textoPersonalizadoPT : textoPersonalizadoES;
    }
  }

  string TraducirPersonalizadoAPortugues(string texto)
  {
    string clave = NormalizarTexto(texto);

    switch (clave)
    {
      case "Reduce el daño Ácido recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano de Ácido recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Indican cuántos puntos puedes gastar en movimiento y habilidades cada turno.":
        return "Pontos que você pode gastar a cada turno para se mover e usar habilidades.";
      case "Reduce el daño Divine recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
      case "Reduce el daño Divino recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano Divino recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Máximo de puntos de Valentía.":
        return "Quantidade máxima de Pontos de Valentia.";
      case "Vanguardia: comienza el combate en la columna frontal.":
        return "Vanguarda: começa o combate na coluna frontal.";
      case "Retaguardia: comienza el combate en la columna trasera.":
        return "Retaguarda: começa o combate na coluna traseira.";
      case "Cada punto reduce 1 punto de daño físico sufrido.":
        return "Cada ponto de Armadura reduz em 1 o dano físico que você recebe.";
      case "Determina Ataque y Daño de habilidades Mágicas. Cada punto de Poder ganado da además +5% de resistencia a Fuego, Hielo, Rayo, Ácido y Arcano.":
        return "Determina o Ataque e o Dano das habilidades mágicas. Cada ponto de Poder ganho aumenta em 5% a resistência a Fogo, Gelo, Raio, Ácido e dano Arcano.";
      case "Tirada de Salvación contra amenazas del entorno.":
        return "Teste de Salvaguarda contra ameaças do ambiente.";
      case "Determina Ataque y Daño de habilidades de Rango. Además aumenta la iniciativa.":
        return "Determina o Ataque e o Dano das habilidades à distância e aumenta a Iniciativa.";
      case "Determina, tras una tirada, el orden del turno al comienzo del combate.":
        return "No início do combate, a rolagem de Iniciativa define a ordem dos turnos.";
      case "Reduce la probabilidad de que te acierten en combate.":
        return "Reduz a chance de um ataque atingir você.";
      case "Reduce el daño Fuego recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano de Fogo recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Reduce el daño Necrótico recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano Necrótico recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Reduce el daño Frío recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano de Frio recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Reduce el daño Arcano recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano Arcano recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Tirada de Salvación contra affecciones del cuerpo.":
      case "Tirada de Salvación contra afecciones del cuerpo.":
        return "Teste de salvaguarda contra efeitos físicos adversos.";
      case "Reduce el daño Eléctrico recibido. Cada punto: -5% de daño (máx. 75%); en negativo, +5% por punto.":
        return "Reduz o dano Elétrico recebido. Cada ponto: -5% de dano (máx. 75%); se negativo, +5% por ponto.";
      case "Tirada de Salvación contra afecciones de la mente.":
        return "Teste de salvaguarda contra efeitos mentais.";
      case "Medio: comienza el combate en la columna del medio.":
        return "Meio: começa o combate na coluna do meio.";
      case "Reduce el daño Arcano recibido.":
        return "Reduz o dano Arcano recebido.";
      case "Reduce el daño Divine recibido.":
        return "Reduz o dano Divino recebido.";
      case "Reduce el daño Eléctrico recibido.":
        return "Reduz o dano Elétrico recebido.";
      case "Reduce el daño Frío recibido.":
        return "Reduz o dano de Frio recebido.";
      case "Reduce el daño Fuego recibido.":
        return "Reduz o dano de Fogo recebido.";
      case "Reduce el daño Necrótico recibido.":
        return "Reduz o dano Necrótico recebido.";
      case "Reduce el daño Ácido recibido.":
        return "Reduz o dano de Ácido recebido.";
      default:
        return texto;
    }
  }

  string NormalizarTexto(string texto)
  {
    if (string.IsNullOrWhiteSpace(texto))
    {
      return string.Empty;
    }

    return Regex.Replace(texto, @"\s+", " ").Trim();
  }
}
