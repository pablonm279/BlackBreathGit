using System.Collections.Generic;
using UnityEngine;

// Rework de mejoras de caravana y consumo diario (pedido de Pablo 2026-12-15).
// - La caravana come una vez por dia, al amanecer. Si faltan Suministros: -1 Esperanza cada 3 que faltan.
// - Las mejoras se encargan en el libro de la Caravana, se pagan al encargarlas y se terminan al cerrarlo.
public static class MejorasCaravanaBalance
{
  // Carro Almacen (Despensa): -5% de consumo y +10% de Recoleccion de Suministros por nivel desde el II.
  public const int ReduccionConsumoPorNivelAlmacen = 5;
  public const int BonusRecoleccionPorNivelAlmacen = 10;
  // Antorchas: cada Material dura 2 h de noche en el nivel I y media hora mas por nivel.
  public const float HorasPorMaterialAntorchasBase = 2f;
  public const float HorasPorMaterialAntorchasPorNivel = 0.5f;
  // Hambre: se pierde 1 Esperanza por cada 3 Suministros que no se pudieron comer.
  public const int SuministrosFaltantesPorEsperanza = 3;
  // Bajas raciones (2026-12-15): -30% de consumo diario; cada amanecer -Esperanza = 5% de la poblacion (hacia arriba).
  public const float MultiplicadorConsumoBajasRaciones = 0.7f;
  public const float EsperanzaBajasRacionesPorPoblacion = 0.05f;

  public static int ReduccionConsumoAlmacen(int nivel) => ReduccionConsumoPorNivelAlmacen * Mathf.Max(0, nivel - 1);
  public static int BonusRecoleccionSuministrosAlmacen(int nivel) => BonusRecoleccionPorNivelAlmacen * Mathf.Max(0, nivel - 1);
  public static float HorasPorMaterialAntorchas(int nivel) =>
    HorasPorMaterialAntorchasBase + HorasPorMaterialAntorchasPorNivel * Mathf.Max(0, nivel - 1);
}

public partial class CampaignManager
{
  // ------------------------------------------------------------------ Consumo diario

  // Racion de un dia: civiles y milicianos 1, bueyes 2, con la Despensa (Carro Almacen) y el sequito de Refugiados.
  public float ObtenerConsumoDiarioSuministros() => ObtenerConsumoDiarioSuministros(mejoraCaravanaAlmacen);

  internal float ObtenerConsumoDiarioSuministros(int nivelAlmacen) => ConsumoDiario(nivelAlmacen, bajasRaciones);

  // La vista previa puede probar ambos regímenes sin modificar la partida.
  float ConsumoDiario(int nivelAlmacen, bool reducidas)
  {
    float consumo = ObtenerPoblacionConsumoComida() + GetBueyesActual() * 2;
    consumo = consumo / 100f * (100 - MejorasCaravanaBalance.ReduccionConsumoAlmacen(nivelAlmacen));
    if (scMenuSequito != null && scMenuSequito.TieneSequito(8)) { consumo -= 18; } // Refugiados: comen la mitad
    if (reducidas) { consumo *= MejorasCaravanaBalance.MultiplicadorConsumoBajasRaciones; }
    return Mathf.Max(0f, consumo);
  }

  // CambiarEsperanzaActual aplica Consuelo a cada pérdida por separado.
  internal int PerdidaEsperanzaPrevista(int perdida) => debugIgnorarCombates ? 0 :
    Mathf.Max(0, perdida - Mathf.Min(2, CuantosPersonajesHacenTalActividad(21) * 2));

  // Bajas raciones: estado listo para que la UI (interruptor bajo los Suministros) lo lea y lo alterne.
  bool bajasRaciones;
  public bool BajasRaciones => bajasRaciones;

  public void AlternarBajasRaciones() => SetBajasRaciones(!bajasRaciones);

  public void SetBajasRaciones(bool activas)
  {
    if (LibroUI.TutorialClasico) { activas = false; }
    if (bajasRaciones == activas) { return; }
    bajasRaciones = activas;
    ActualizarUISuministrosDesdeEstadoActual();
    // El interruptor ya confirma el estado. Una cola de avisos mostraría raciones obsoletas.
    EscribirLogEnBitacoraSinTextoFlotante(activas
      ? BitacoraTextos.T("-La caravana pasa a bajas raciones.", "-The caravan goes on short rations.",
          "-A caravana passa a rações reduzidas.", "-车队改为削减口粮。")
      : BitacoraTextos.T("-La caravana vuelve a raciones completas.", "-The caravan returns to full rations.",
          "-A caravana volta às rações completas.", "-车队恢复正常口粮。"));
  }

  public int EsperanzaPorBajasRaciones() =>
    Mathf.CeilToInt(ObtenerPoblacionTotal() * MejorasCaravanaBalance.EsperanzaBajasRacionesPorPoblacion);

  // True si avanzar 'horas' desde ahora cruza el proximo amanecer (momento en que la caravana come).
  public bool CruzaAmanecer(float horas)
  {
    return horas > 0f && horasTotales + horas >= ObtenerSiguienteHoraAbsoluta(horasTotales, HoraFinNoche) - 0.0001d;
  }

  // Se llama una vez en cada amanecer, desde AvanzarTiempoCampania.
  private void ConsumirRacionDiaria()
  {
    if (bajasRaciones)
    {
      int desanimo = EsperanzaPorBajasRaciones();
      if (desanimo > 0)
      {
        CambiarEsperanzaActual(-desanimo);
        EscribirLog(BitacoraTextos.T(
          $"-Las bajas raciones desaniman a la caravana. -{desanimo} Esperanza.",
          $"-Short rations dishearten the caravan. -{desanimo} Hope.",
          $"-As rações reduzidas desanimam a caravana. -{desanimo} de Esperança.",
          $"-削减口粮令车队士气低落。希望 -{desanimo}。"));
      }
    }

    int consumo = (int)ObtenerConsumoDiarioSuministros();
    if (consumo <= 0) { return; }

    int comido = Mathf.Min(Mathf.Max(0, SuministrosActuales), consumo);
    int falta = consumo - comido;
    if (comido > 0)
    {
      int antes = SuministrosActuales;
      CambiarSuministrosActuales(-comido);
      RegistrarAvisoRacion(antes - SuministrosActuales);
    }

    EscribirLog(BitacoraTextos.T(
      $"-La caravana consumió {comido} Suministros al amanecer.",
      $"-The caravan consumed {comido} Supplies at dawn.",
      $"-A caravana consumiu {comido} Suprimentos ao amanhecer.",
      $"-车队在黎明时消耗了 {comido} 补给。"));

    if (falta <= 0) { return; }

    int esperanzaPerdida = Mathf.CeilToInt(falta / (float)MejorasCaravanaBalance.SuministrosFaltantesPorEsperanza);
    CambiarEsperanzaActual(-esperanzaPerdida);
    EscribirAdvertenciaLog(BitacoraTextos.T(
      $"-Faltaron {falta} Suministros para alimentar a la caravana. -{esperanzaPerdida} Esperanza.",
      $"-The caravan was {falta} Supplies short of a full ration. -{esperanzaPerdida} Hope.",
      $"-Faltaram {falta} Suprimentos para alimentar a caravana. -{esperanzaPerdida} de Esperança.",
      $"-车队缺少 {falta} 补给，未能吃饱。希望 -{esperanzaPerdida}。"));
  }

  int racionAvisoPendiente, racionAvisoVisible;
  float racionAvisoUltima, racionAvisoInicio;
  int racionAvisoIdioma = -1;
  RectTransform racionAvisoPanel, racionAvisoRaiz, racionAvisoBarra;
  CanvasGroup racionAvisoGrupo;
  TMPro.TMP_Text racionAvisoTexto;
  readonly Vector3[] racionAvisoEsquinas = new Vector3[4];
  const float DuracionAvisoRacion = 4f;

  void RegistrarAvisoRacion(int descuentoReal)
  {
    if (descuentoReal <= 0 || LibroUI.TutorialClasico || TutorialDirector.HayTutorialActivoOPendiente()
        || (scTutorialManager != null && scTutorialManager.tutorialActivo)) return;
    racionAvisoPendiente += descuentoReal;
    racionAvisoUltima = Time.unscaledTime;
  }

  void OcultarAvisoRacion()
  {
    if (racionAvisoPanel) racionAvisoPanel.gameObject.SetActive(false);
    racionAvisoVisible = 0;
  }

  void LimpiarAvisoRacion()
  {
    racionAvisoPendiente = 0;
    OcultarAvisoRacion();
  }

  static string TextoAvisoRacion(int cantidad) => cantidad == 1
    ? BitacoraTextos.T("Se consumió 1 suministro", "Used 1 supply", "Foi consumido 1 suprimento", "消耗了 1 份补给")
    : BitacoraTextos.T($"Se consumieron {cantidad} suministros", $"Used {cantidad} supplies",
        $"Foram consumidos {cantidad} suprimentos", $"消耗了 {cantidad} 份补给");

  bool CrearAvisoRacion()
  {
    var canvas = valueSuministros ? valueSuministros.GetComponentInParent<Canvas>() : null;
    if (!canvas || !(canvas.rootCanvas.transform is RectTransform raiz)) return false;
    Transform soporteHUD = valueSuministros.GetComponentInParent<HudAscuaCampania>() is HudAscuaCampania hud ? hud.transform : raiz;
    foreach (string ruta in new[] { "V2-BarraSubmenus/Cuero inferior", "V2-BarraPersonajes/Cuero inferior",
                                   "V2-PanelViaje/Cuero inferior" })
    {
      racionAvisoBarra = soporteHUD.Find(ruta) as RectTransform;
      if (racionAvisoBarra) break;
    }
    // En HUD sin banda Ascua identificable no tapamos otro control con un ancla aproximada.
    if (!racionAvisoBarra) return false;

    racionAvisoRaiz = raiz;
    racionAvisoPanel = LibroUI.Caja(raiz, "Aviso de ración diaria", 0, 0, 352, 52);
    racionAvisoPanel.anchorMin = racionAvisoPanel.anchorMax = new Vector2(.5f, 0);
    racionAvisoPanel.pivot = new Vector2(.5f, 0);
    racionAvisoGrupo = racionAvisoPanel.gameObject.AddComponent<CanvasGroup>();
    racionAvisoGrupo.interactable = racionAvisoGrupo.blocksRaycasts = false;
    racionAvisoGrupo.alpha = 0;
    LibroUI.Imagen(racionAvisoPanel, "Marco", 0, 0, 352, 52, null, new Color32(116, 84, 55, 245));
    LibroUI.Imagen(racionAvisoPanel, "Cuero", 2, 2, 348, 48, LibroUI.Arte("Consejo"), new Color32(65, 45, 33, 255));
    LibroUI.Raya(racionAvisoPanel, 53, 44, 282);
    var emblema = Resources.Load<Sprite>("Imagenes/RecursosSprites/suministros");
    if (emblema)
    {
      var imagen = LibroUI.Imagen(racionAvisoPanel, "Suministros", 14, 10, 32, 32, emblema, Color.white);
      imagen.preserveAspect = true;
    }
    racionAvisoTexto = LibroUI.Texto(racionAvisoPanel, "", emblema ? 55 : 15, 4, emblema ? 280 : 320, 40,
        21, new Color32(249, 226, 186, 255));
    racionAvisoPanel.gameObject.SetActive(false);
    return true;
  }

  void ActualizarAvisoRacion()
  {
    if (racionAvisoPendiente == 0 && racionAvisoVisible == 0) return;

    float ahora = Time.unscaledTime;
    if (racionAvisoPendiente > 0 && ahora - racionAvisoUltima > 16f) racionAvisoPendiente = 0;
    if (LibroUI.TutorialClasico || TutorialDirector.HayTutorialActivoOPendiente()
        || (scTutorialManager != null && scTutorialManager.tutorialActivo))
    {
      LimpiarAvisoRacion();
      return;
    }
    if (!goCanvas || !goCanvas.activeInHierarchy || IntroCampaniaActivaOPendiente
        || OpcionesCargarPlayerPrefsUI.HayAbierta || HayInteraccionTransitoriaActiva()
        || AvisoMuerteUI.Abierto || (scAdministradorEscenas != null && scAdministradorEscenas.escenaActual != 0)
        || (TryGetComponent<CampamentoDescanso>(out var vistaDescanso) && vistaDescanso.Reproduciendo)
        || (BattleManager.Instance != null && BattleManager.Instance.EntradaBatallaBloqueadaPorUI))
    {
      OcultarAvisoRacion();
      return;
    }
    if (!racionAvisoPanel && !CrearAvisoRacion()) return;
    if (!racionAvisoBarra || !racionAvisoBarra.gameObject.activeInHierarchy)
    {
      OcultarAvisoRacion();
      return;
    }

    if (racionAvisoVisible > 0 && ahora - racionAvisoInicio >= DuracionAvisoRacion)
      OcultarAvisoRacion();
    if (racionAvisoPendiente > 0)
    {
      racionAvisoVisible += racionAvisoPendiente;
      racionAvisoPendiente = 0;
      racionAvisoInicio = ahora;
      racionAvisoIdioma = -1;
      racionAvisoPanel.SetAsLastSibling();
      racionAvisoPanel.gameObject.SetActive(true);
    }
    if (racionAvisoVisible <= 0) return;
    float edad = ahora - racionAvisoInicio;
    if (edad >= DuracionAvisoRacion)
    {
      OcultarAvisoRacion();
      return;
    }
    if (racionAvisoIdioma != BitacoraTextos.Idioma)
    {
      racionAvisoIdioma = BitacoraTextos.Idioma;
      racionAvisoTexto.text = TextoAvisoRacion(racionAvisoVisible);
    }
    float entrada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edad / .22f));
    float salida = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((DuracionAvisoRacion - edad) / .45f));
    racionAvisoGrupo.alpha = entrada * salida;
    bool quieto = AccessibilitySettings.ReduceFlashes || AccessibilitySettings.ReduceCameraSway
        || AccessibilitySettings.ReduceShake;
    float elevacion = quieto ? 0f : 6f * (entrada - 1f) + 4f * (1f - salida);
    racionAvisoBarra.GetWorldCorners(racionAvisoEsquinas);
    var superior = racionAvisoRaiz.InverseTransformPoint(
      (racionAvisoEsquinas[1] + racionAvisoEsquinas[2]) * .5f);
    var area = racionAvisoRaiz.rect;
    float escala = Mathf.Min(1f, Mathf.Max(.05f, (area.width - 16f) / 352f));
    racionAvisoPanel.localScale = Vector3.one * escala;
    float baseY = Mathf.Clamp(superior.y + 12f + elevacion, area.yMin, Mathf.Max(area.yMin, area.yMax - 58f * escala));
    racionAvisoPanel.localPosition = new Vector3(area.center.x, baseY, 0f);
  }

  // Texto del HUD debajo de los Suministros: cuantos dias alcanzan.
  (int consumo, int stock, int idioma) ultimoIndicador = (-1, -1, -1);
  internal void RefrescarIndicadorRaciones()
  {
    // También cambia al incorporar civiles, perder bueyes, mejorar la Despensa o cambiar el idioma.
    int consumo = (int)ObtenerConsumoDiarioSuministros();
    var actual = (consumo, SuministrosActuales, BitacoraTextos.Idioma);
    if (actual == ultimoIndicador) return;
    ultimoIndicador = actual;
    if (valueCantdescansos) valueCantdescansos.text = TextoDiasSuministros();
    if (alertaSuministros) alertaSuministros.SetActive(SuministrosActuales < consumo);
  }

  internal string TextoDiasSuministros()
  {
    // ConsumirRacionDiaria trunca el importe una sola vez antes de cobrarlo.
    int consumo = (int)ObtenerConsumoDiarioSuministros();
    if (consumo == 0) return BitacoraTextos.T("Sin gasto", "No cost", "Sem gasto", "无消耗");
    long decimas = 10L * Mathf.Max(0, SuministrosActuales) / consumo;
    bool coma = BitacoraTextos.Idioma == TRADU.IdiomaEspanol || BitacoraTextos.Idioma == TRADU.IdiomaPortugues;
    string cantidad = (decimas / 10).ToString();
    if (decimas % 10 != 0) cantidad += (coma ? "," : ".") + decimas % 10;
    if (decimas == 0 && SuministrosActuales > 0) cantidad = coma ? "<0,1" : "<0.1";
    string unidad = decimas == 10 ? BitacoraTextos.T("día", "day", "dia", "天")
                                  : BitacoraTextos.T("días", "days", "dias", "天");
    return $"<i>{cantidad} {unidad}</i>";
  }

  // La milicia usa una Image en la barra. Adaptar su emblema sólo para esta ayuda.
  static TMPro.TMP_SpriteAsset iconosRaciones;
  static bool PrepararIconosRaciones(TMPro.TMP_Text texto)
  {
    if (!iconosRaciones)
    {
      const string ruta = "Imagenes/RecursosSprites/";
      var civiles = Resources.Load<TMPro.TMP_SpriteAsset>(ruta + "civiles");
      var bueyes = Resources.Load<TMPro.TMP_SpriteAsset>(ruta + "bueyes");
      var emblema = VistaMilicia.Emblema;
      if (!civiles || !bueyes || !emblema) return false;
      var atlas = Instantiate(civiles);
      atlas.name = "MiliciaRaciones";
      atlas.hideFlags = HideFlags.HideAndDontSave;
      atlas.spriteSheet = emblema.texture;
      atlas.material = new Material(civiles.material) {
        mainTexture = emblema.texture, hideFlags = HideFlags.HideAndDontSave
      };
      var rect = emblema.rect;
      var glifo = atlas.spriteGlyphTable[0];
      glifo.sprite = emblema;
      glifo.glyphRect = new UnityEngine.TextCore.GlyphRect((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);
      atlas.spriteCharacterTable[0].name = "milicia";
      atlas.fallbackSpriteAssets = new List<TMPro.TMP_SpriteAsset> { civiles, bueyes };
      atlas.UpdateLookupTables();
      iconosRaciones = atlas;
    }
    texto.spriteAsset = iconosRaciones;
    return true;
  }

  string AyudaRaciones(bool comparar)
  {
    int stock = GetSuministrosActuales();
    int cada = MejorasCaravanaBalance.SuministrosFaltantesPorEsperanza;
    string Resumen(bool bajas)
    {
      int racion = (int)ConsumoDiario(mejoraCaravanaAlmacen, bajas);
      int falta = Mathf.Max(0, racion - stock);
      int hambre = falta > 0 ? PerdidaEsperanzaPrevista(Mathf.CeilToInt(falta / (float)cada)) : 0;
      int perdida = hambre + (bajas ? PerdidaEsperanzaPrevista(EsperanzaPorBajasRaciones()) : 0);
      string modo = bajas ? BitacoraTextos.T("Bajas", "Short", "Reduzidas", "削减") :
        BitacoraTextos.T("Completas", "Full", "Completas", "全额");
      if (bajas == BajasRaciones) modo = "<color=#FFDA96><b>" + modo + "</b></color>";
      string costo = perdida == 0 ? "0" : "-" + perdida;
      string texto = BitacoraTextos.T(
        $"{modo} · {racion} suministros · {costo} Esperanza",
        $"{modo} · {racion} supplies · {costo} Hope",
        $"{modo} · {racion} suprimentos · {costo} Esperança",
        $"{modo} · {racion} 补给 · {costo} 希望");
      if (falta > 0)
        texto += "\n<color=#FF9B7C>" + BitacoraTextos.T(
          $"Faltan {falta}. Se consumen los {stock} disponibles.",
          $"Short by {falta}. All {stock} in stock will be used.",
          $"Faltam {falta}. Consome todo o estoque ({stock}).",
          $"还缺 {falta}，将用尽现有的 {stock} 份补给。") + "</color>";
      return texto;
    }

    string titulo = BitacoraTextos.T("Próximo amanecer", "Next dawn", "Próximo amanhecer", "下一个黎明");
    string encabezado = $"<b>{titulo} · {HoraFinNoche:00}:00</b>\n";
    if (comparar)
    {
      int ahorro = Mathf.RoundToInt(100 * (1 - MejorasCaravanaBalance.MultiplicadorConsumoBajasRaciones));
      int porcentaje = Mathf.RoundToInt(100 * MejorasCaravanaBalance.EsperanzaBajasRacionesPorPoblacion);
      int coste = PerdidaEsperanzaPrevista(EsperanzaPorBajasRaciones());
      return encabezado + Resumen(false) + "\n" + Resumen(true) + "\n\n" + BitacoraTextos.T(
        $"Bajas raciones reducen el consumo un {ahorro}%. Cada amanecer cuestan el {porcentaje}% de la población en Esperanza, redondeado hacia arriba. Coste actual {coste}, más el hambre si falta comida.",
        $"Short rations cut consumption by {ahorro}%. Each dawn costs Hope equal to {porcentaje}% of the population, rounded up. Current cost {coste}, plus hunger if food runs short.",
        $"Rações reduzidas poupam {ahorro}%. A cada amanhecer custam em Esperança {porcentaje}% da população, arredondados para cima. Custo atual {coste}, mais a fome se faltar comida.",
        $"削减口粮可节省 {ahorro}% 的补给。每天黎明损失相当于人口 {porcentaje}% 的希望，向上取整。当前消耗 {coste} 点，缺粮会额外损失希望。")
        + "\n\n<b>" + (BajasRaciones
          ? BitacoraTextos.T("Volver a raciones completas", "Restore full rations", "Voltar às rações completas", "恢复全额口粮")
          : BitacoraTextos.T("Activar bajas raciones", "Switch to short rations", "Reduzir rações", "削减口粮")) + "</b>";
    }
    int consumo = (int)ObtenerConsumoDiarioSuministros();
    int costeBajas = BajasRaciones ? PerdidaEsperanzaPrevista(EsperanzaPorBajasRaciones()) : 0;
    string esperanza = BitacoraTextos.T("Esperanza", "Hope", "Esperança", "希望");
    string Dorado(string valor) => $"<color=#FFDA96><b>{valor}</b></color>";
    string Amanecer(string nombre, int disponibles)
    {
      int saldo = disponibles - consumo;
      int perdida = costeBajas + PerdidaEsperanzaPrevista(Mathf.CeilToInt(Mathf.Max(0, -saldo) / (float)cada));
      string balance = saldo < 0
        ? BitacoraTextos.T($"Faltan {-saldo}", $"Short by {-saldo}", $"Faltam {-saldo}", $"缺少 {-saldo}")
        : BitacoraTextos.T($"Quedan {saldo}", $"{saldo} left", $"Restam {saldo}", $"剩余 {saldo}");
      string color = saldo < 0 ? "#FF987D" : "#B9DAA4";
      string coste = perdida > 0 ? $"<color=#FF987D>-{perdida} {esperanza}</color>" : $"0 {esperanza}";
      return $"<b>{nombre}</b>\n<color={color}>{balance}</color>  ·  {coste}";
    }

    string fila = PrepararIconosRaciones(tooltipGOSuministros.GetComponentInChildren<TMPro.TMP_Text>(true))
      ? "<sprite name=\"milicia\"> ×1      <sprite name=\"civiles\"> ×1      <size=135%><sprite name=\"bueyes\"></size> ×2"
      : BitacoraTextos.T("Milicia ×1 · Civil ×1 · Buey ×2", "Militia ×1 · Civilian ×1 · Ox ×2",
          "Milícia ×1 · Civil ×1 · Boi ×2", "民兵 ×1 · 平民 ×1 · 牛 ×2");
    string total = BitacoraTextos.T("Suministros", "Supplies", "Suprimentos", "补给");
    string diario = BitacoraTextos.T("Consumo diario", "Daily consumption", "Consumo diário", "每日消耗");
    string siguiente = BitacoraTextos.T("Segundo amanecer", "Following dawn", "Segundo amanhecer", "第二次黎明");
    string peso = BitacoraTextos.T("Peso", "Weight", "Peso", "重量");
    string info = Dorado($"{total} · {stock}") + "   " + TextoDiasSuministros()
      + $"\n{diario}   " + Dorado(consumo.ToString()) + "\n" + fila
      + "\n\n" + Amanecer($"{titulo} · {HoraFinNoche:00}:00", stock)
      + "\n" + Amanecer(siguiente, Mathf.Max(0, stock - consumo))
      + "\n\n<size=90%><color=#D1BC9E>" + BitacoraTextos.T(
          $"-1 Esperanza por cada {cada} faltantes o fracción.",
          $"-1 Hope per {cada} missing supplies, rounded up.",
          $"-1 Esperança a cada {cada} em falta ou fração.",
          $"每缺 {cada} 份补给损失 1 点希望，不足 {cada} 份按 {cada} 份计。")
      + $"\n{peso} · {stock}</color></size>";
    if (stock >= 5)
      info += "\n" + Dorado(BitacoraTextos.T("Clic para descartar 5", "Click to discard 5", "Clique para descartar 5", "点击丢弃 5 份"))
        + $"  <color=#FF987D>-1 {esperanza}</color>";
    return info;
  }

  // ------------------------------------------------------------------ Obras de caravana

  internal readonly List<int> obrasEncargadas = new List<int>();
  readonly List<int> obrasPagadas = new List<int>();
  internal readonly List<int> obrasEnCurso = new List<int>();
  readonly List<int> obrasEnCursoCosto = new List<int>();

  public bool ObraEncargada(int obra) => obrasEncargadas.Contains(obra);
  public bool ObraEnCurso(int obra) => obrasEnCurso.Contains(obra);

  public int CostoPagadoObra(int obra)
  {
    int i = obrasEncargadas.IndexOf(obra);
    return i >= 0 ? obrasPagadas[i] : 0;
  }

  public int CostoObrasEncargadas()
  {
    int total = 0;
    foreach (int pago in obrasPagadas) total += pago;
    return total;
  }

  public void AlternarObraEncargada(int obra)
  {
    if (obra < 0 || obra > MenuCaravana.ObraDefensas || ObraEnCurso(obra)) return;
    int indice = obrasEncargadas.IndexOf(obra);
    if (indice >= 0)
    {
      int pago = obrasPagadas[indice];
      obrasEncargadas.RemoveAt(indice);
      obrasPagadas.RemoveAt(indice);
      CambiarMaterialesActuales(pago);
      return;
    }

    if (!scMenuCaravana || MenuCaravana.NivelObra(this, obra) >= MenuCaravana.MaxTierMejoraCaravana) return;
    int costo = scMenuCaravana.CostoObra(obra);
    if (costo < 0 || costo > MaterialesActuales) return;
    obrasEncargadas.Add(obra);
    obrasPagadas.Add(costo);
    CambiarMaterialesActuales(-costo);
  }

  // Al confirmar sólo se cierra la posibilidad de cancelar. El saldo ya se descontó.
  // Las obras propias de la Caravana conservan el costo, nivel y requisitos de su menú.
  internal bool TryCompletarObraProductiva(int obra)
  {
    if (estadosCaravana == null || estadosCaravana.ObtenerStacks(TipoEstadoCaravana.Productivos) <= 0
      || obra < 0 || obra > MenuCaravana.ObraDefensas || !scMenuCaravana
      || estadosCaravana.DescansoActualImpideIniciarObras || ObraEncargada(obra) || ObraEnCurso(obra)
      || MenuCaravana.NivelObra(this, obra) >= MenuCaravana.MaxTierMejoraCaravana) return false;

    int costo = scMenuCaravana.CostoObra(obra);
    if (costo < 0 || costo > MaterialesActuales) return false;
    int anterior = MenuCaravana.NivelObra(this, obra);
    CambiarMaterialesActuales(-costo);
    if (!scMenuCaravana.CompletarObra(obra, costo))
    {
      CambiarMaterialesActuales(costo);
      return false;
    }
    estadosCaravana.ConsumirProductivos();
    string nombre = MenuCaravana.NombreObra(obra);
    libroObras.Insert(0, BitacoraTextos.T("Día ", "Day ", "Dia ", "第 ") + numeroTurno + "   ·   " + nombre
      + "   " + anterior + " → " + (anterior + 1) + "   ·   -" + costo);
    EscribirLog(BitacoraTextos.T($"-Productivos: {nombre} sube a nivel {anterior + 1} al instante.",
      $"-Productive: {nombre} immediately reaches level {anterior + 1}.",
      $"-Produtivos: {nombre} chega ao nível {anterior + 1} na hora.", $"-高效：{nombre}立即升到{anterior + 1}级。"));
    return true;
  }

  internal void IniciarObrasEncargadas()
  {
    if (!scMenuCaravana || obrasEncargadas.Count == 0) return;
    if (estadosCaravana != null && estadosCaravana.DescansoActualImpideIniciarObras)
    {
      EscribirLog(BitacoraTextos.T("-Improductivos: las obras pagadas quedan pendientes durante este descanso.",
        "-Unproductive: paid upgrades stay queued during this rest.",
        "-Improdutivos: as melhorias pagas ficam pendentes neste descanso.", "-低效：已支付的升级在本次休整期间继续排队。"));
      return;
    }
    for (int i = 0; i < obrasEncargadas.Count; i++)
    {
      int obra = obrasEncargadas[i];
      int pago = obrasPagadas[i];
      if (MenuCaravana.NivelObra(this, obra) >= MenuCaravana.MaxTierMejoraCaravana)
      {
        CambiarMaterialesActuales(pago);
        continue;
      }
      obrasEnCurso.Add(obra);
      obrasEnCursoCosto.Add(pago);
      string nombre = MenuCaravana.NombreObra(obra);
      EscribirLog(BitacoraTextos.T(
        $"-Durante el descanso se trabaja en {nombre}.",
        $"-During the rest, work begins on {nombre}.",
        $"-Durante o descanso, começa a obra de {nombre}.",
        $"-休整期间开始建造{nombre}。"));
    }
    obrasEncargadas.Clear();
    obrasPagadas.Clear();
  }

  // Al terminar el descanso: las obras en curso suben un nivel.
  internal void CompletarObrasEnCurso()
  {
    if (obrasEnCurso.Count == 0) { return; }

    for (int i = 0; i < obrasEnCurso.Count; i++)
    {
      int obra = obrasEnCurso[i];
      int costo = i < obrasEnCursoCosto.Count ? obrasEnCursoCosto[i] : 0;
      int nivelAnterior = MenuCaravana.NivelObra(this, obra);
      if (scMenuCaravana == null || !scMenuCaravana.CompletarObra(obra, costo)) { continue; }

      string nombre = MenuCaravana.NombreObra(obra);
      libroObras.Insert(0, BitacoraTextos.T("Día ", "Day ", "Dia ", "第 ") + numeroTurno + "   ·   " + nombre
        + "   " + nivelAnterior + " → " + (nivelAnterior + 1) + "   ·   −" + costo);
      EscribirLog(BitacoraTextos.T(
        $"-Terminó la obra: {nombre} sube a nivel {nivelAnterior + 1}.",
        $"-Works finished: {nombre} reaches level {nivelAnterior + 1}.",
        $"-Obra concluída: {nombre} sobe para o nível {nivelAnterior + 1}.",
        $"-工程完成：{nombre}提升至 {nivelAnterior + 1} 级。"));
    }

    obrasEnCurso.Clear();
    obrasEnCursoCosto.Clear();
  }

  // La versión anterior no había cobrado los encargos. Migrar después de
  // restaurar el grupo, sus descuentos y el saldo, sin tocar las obras en curso.
  void MigrarEncargosSinPago(CampaignSaveData data)
  {
    if (data.obrasCaravanaEncargadas == null || data.obrasCaravanaPagadas?.Count > 0) return;
    foreach (int obra in data.obrasCaravanaEncargadas)
    {
      if (obra < 0 || obra > MenuCaravana.ObraDefensas || ObraEncargada(obra) || ObraEnCurso(obra)) continue;
      AlternarObraEncargada(obra);
      string nombre = MenuCaravana.NombreObra(obra);
      if (!ObraEncargada(obra))
        EscribirAdvertenciaLog(BitacoraTextos.T($"-Se canceló el encargo anterior de {nombre} sin cargo.",
          $"-Previous order for {nombre} cancelled without charge.", $"-Pedido anterior de {nombre} cancelado sem cobrança.", $"-已取消旧委托「{nombre}」，未扣除材料。"));
      else
        EscribirLog(BitacoraTextos.T($"-Encargo anterior pagado: {nombre}", $"-Previous order paid: {nombre}",
          $"-Pedido anterior pago: {nombre}", $"-旧委托已付款：{nombre}") + " (−" + CostoPagadoObra(obra) + ")");
    }
  }

  void GuardarObrasCaravana(CampaignSaveData data)
  {
    data.obrasCaravanaEncargadas = new List<int>(obrasEncargadas);
    data.obrasCaravanaPagadas = new List<int>(obrasPagadas);
    data.obrasCaravanaEnCurso = new List<int>(obrasEnCurso);
    data.obrasCaravanaCostoEnCurso = new List<int>(obrasEnCursoCosto);
    data.bajasRaciones = bajasRaciones;
  }

  // data null = campaña nueva.
  void CargarObrasCaravana(CampaignSaveData data)
  {
    obrasEncargadas.Clear();
    obrasPagadas.Clear();
    obrasEnCurso.Clear();
    obrasEnCursoCosto.Clear();
    bajasRaciones = data != null && data.bajasRaciones;
    if (data == null) { return; }
    var pedidos = data.obrasCaravanaEncargadas;
    var pagos = data.obrasCaravanaPagadas;
    if (pedidos != null && pagos != null && pagos.Count == pedidos.Count)
    {
      for (int i = 0; i < pedidos.Count; i++)
      {
        int id = pedidos[i];
        if (id < 0 || id > MenuCaravana.ObraDefensas || pagos[i] < 0 ||
            ObraEncargada(id) || data.obrasCaravanaEnCurso?.Contains(id) == true) continue;
        obrasEncargadas.Add(id);
        obrasPagadas.Add(pagos[i]);
      }
    }
    if (data.obrasCaravanaEnCurso != null) { obrasEnCurso.AddRange(data.obrasCaravanaEnCurso); }
    if (data.obrasCaravanaCostoEnCurso != null) { obrasEnCursoCosto.AddRange(data.obrasCaravanaCostoEnCurso); }
  }
}
