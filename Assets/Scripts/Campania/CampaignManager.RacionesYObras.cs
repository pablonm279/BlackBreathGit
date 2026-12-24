using System.Collections.Generic;
using static BitacoraTextos;
using UnityEngine;

// Rework de mejoras de caravana y consumo diario (pedido de Pablo 2026-12-15).
// - La caravana come una vez por dia, al amanecer. Si faltan Suministros: -1 Esperanza cada 3 que faltan.
// - Las mejoras se encargan en el libro de la Caravana, se pagan y completan al terminar el descanso.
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
  // Temporal: no exponer el selector ni activar bajas raciones desde una partida guardada.
  public static bool SelectorRacionesHabilitado => false;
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

  internal float ObtenerConsumoDiarioSuministros(int nivelAlmacen) => ConsumoDiario(nivelAlmacen, BajasRaciones);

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
  public bool BajasRaciones => MejorasCaravanaBalance.SelectorRacionesHabilitado && bajasRaciones;

  public void AlternarBajasRaciones() => SetBajasRaciones(!BajasRaciones);

  public void SetBajasRaciones(bool activas)
  {
    if (!MejorasCaravanaBalance.SelectorRacionesHabilitado || LibroUI.TutorialClasico) { activas = false; }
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
    if (BajasRaciones)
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
    if (consumo <= 0) { EncolarVineta(TipoVineta.Amanecer, 0); return; }

    int comido = Mathf.Min(Mathf.Max(0, SuministrosActuales), consumo);
    int falta = consumo - comido;
    if (comido > 0)
    {
      int antes = SuministrosActuales;
      CambiarSuministrosActuales(-comido);
      comido = antes - SuministrosActuales;
    }

    EncolarVineta(TipoVineta.Amanecer, comido);
    EscribirLog(BitacoraTextos.T(
      $"-La caravana consumió {comido} Suministros al amanecer.",
      $"-The caravan consumed {comido} Supplies at dawn.",
      $"-A caravana consumiu {comido} Suprimentos ao amanhecer.",
      $"-车队在黎明时消耗了 {comido} 补给。"), textoFlotante: "");

    if (falta <= 0) { return; }

    int esperanzaPerdida = Mathf.CeilToInt(falta / (float)MejorasCaravanaBalance.SuministrosFaltantesPorEsperanza);
    CambiarEsperanzaActual(-esperanzaPerdida);
    EscribirAdvertenciaLog(BitacoraTextos.T(
      $"-Faltaron {falta} Suministros para alimentar a la caravana. -{esperanzaPerdida} Esperanza.",
      $"-The caravan was {falta} Supplies short of a full ration. -{esperanzaPerdida} Hope.",
      $"-Faltaram {falta} Suprimentos para alimentar a caravana. -{esperanzaPerdida} de Esperança.",
      $"-车队缺少 {falta} 补给，未能吃饱。希望 -{esperanzaPerdida}。"));
  }

  enum TipoVineta { Clima, Noche, Amanecer }
  readonly Queue<(TipoVineta tipo, int valor, int anterior)> vinetas = new();
  (TipoVineta tipo, int valor, int anterior) vineta;
  bool vinetaVisible;
  int ultimoClimaAvisado, zonaAvisada;
  const float DuracionVineta = 5f;
  const float MargenBajoCabecera = 100f;
  float edadVineta;
  RectTransform panelVineta, raizVineta, barraVineta;
  CanvasGroup grupoVineta;
  TMPro.TMP_Text textoVineta;
  UnityEngine.UI.Image iconoVineta;
  readonly Vector3[] esquinasVineta = new Vector3[4];

  void EncolarVineta(TipoVineta tipo, int valor = 0, int anterior = 0)
  {
    if (!Application.isPlaying || LibroUI.TutorialClasico || TutorialDirector.HayTutorialActivoOPendiente()
        || (scTutorialManager && scTutorialManager.tutorialActivo)) return;
    vinetas.Enqueue((tipo, valor, anterior));
  }

  void LimpiarAvisoRacion()
  {
    vinetas.Clear();
    vinetaVisible = false;
    ultimoClimaAvisado = zonaAvisada = 0;
    if (panelVineta) panelVineta.gameObject.SetActive(false);
  }

  static string TextoClimaVineta(int clima, int anterior, int zona)
  {
    var region = zona switch {
      1 => BitacoraTextos.T("el Bosque Ardiente", "the Burning Forest", "a Floresta Ardente", "燃烧森林"),
      2 => BitacoraTextos.T("el Paso Vientohelado", "Frozenwind Passage", "a Passagem Vento Gelado", "冰风山口"),
      _ => "Nedukazal"
    };
    return clima switch {
      1 when anterior == 3 => T("El cielo se despeja y la lluvia cesa…","The sky clears and the rain stops…","O céu se abre e a chuva para…","天空放晴，雨停了……"),
      1 when anterior == 12 => T("Las llamas del bosque pierden fuerza…","The forest fires begin to die down…","As chamas da floresta perdem força…","森林里的火势减弱了……"),
      1 when anterior == 10 || anterior == 4 => T("Cesa la nevada y se abre el cielo…","The snow stops and the sky clears…","A neve para e o céu se abre…","雪停了，天空放晴……"),
      1 => T("El cielo vuelve a despejarse…","The sky clears once more…","O céu volta a se abrir…","天空再次放晴……"),
      2 => T("El calor arrecia en el camino…","Heat builds along the road…","O calor aumenta pelo caminho…","路上越来越热……"),
      3 => T($"Comienza a llover en {region}…",$"Rain begins to fall in {region}…",$"Começa a chover em {region}…".Replace("em a ","na ").Replace("em o ","no "),$"{region}开始下雨了……"),
      4 => T("Los primeros copos cubren el camino…","The first snowflakes settle on the road…","Os primeiros flocos cobrem o caminho…","雪花开始落在路上……"),
      5 => T("La niebla envuelve a la caravana…","Fog closes in around the caravan…","A neblina envolve a caravana…","浓雾笼罩了车队……"),
      6 => T("Las almas danzan entre los árboles…","Souls dance among the trees…","As almas dançam entre as árvores…","灵魂在林间起舞……"),
      7 => T("Una aurora ilumina el Paso…","Northern lights brighten the pass…","Uma aurora ilumina o passo…","极光照亮了山口……"),
      8 when anterior == 11 => T("Cesa el estruendo del derrumbe…","The rumble of falling rock fades…","Cessa o estrondo do desabamento…","落石的轰鸣渐渐平息……"),
      8 => T("El silencio vuelve a Nedukazal…","Silence returns to Nedukazal…","O silêncio retorna a Nedukazal…","寂静重归内杜卡扎尔……"),
      9 => T("¡Los Zarkil siembran la masacre en Nedukazal!","The Zarkil bring slaughter to Nedukazal!","Os Zarkil espalham o massacre em Nedukazal!","扎尔基尔在内杜卡扎尔大开杀戒！"),
      10 => T("Una tormenta de nieve azota el Paso…","A snowstorm sweeps across the pass…","Uma tempestade de neve assola o passo…","暴风雪席卷山口……"),
      11 => T("¡Un derrumbe sacude las galerías!","A cave-in shakes the tunnels!","Um desabamento sacode as galerias!","塌方震动了隧道！"),
      12 => T("¡Los fuegos del Bosque Ardiente se intensifican!","The fires of the Burning Forest flare up!","As chamas da Floresta Ardente se intensificam!","燃烧森林的火势愈发猛烈！"),
      _ => ClimaPreparacionBatalla.NombreClima(clima,false)
    };
  }

  bool CrearVineta()
  {
    var canvas = valueSuministros ? valueSuministros.GetComponentInParent<Canvas>() : null;
    if (!canvas) return false;
    raizVineta = (RectTransform)canvas.rootCanvas.transform;
    var hud = valueSuministros.GetComponentInParent<HudAscuaCampania>();
    var soporte = hud ? hud.transform : raizVineta;
    barraVineta = soporte.Find("V2-BarraSuperior/Cuero de viaje") as RectTransform;
    if (!barraVineta) return false;
    panelVineta = LibroUI.Caja(raizVineta,"Viñeta de campaña",0,0,660,68);
    panelVineta.anchorMin = panelVineta.anchorMax = panelVineta.pivot = new Vector2(.5f,1);
    grupoVineta = panelVineta.gameObject.AddComponent<CanvasGroup>();
    grupoVineta.interactable = grupoVineta.blocksRaycasts = false;
    iconoVineta = LibroUI.Imagen(panelVineta,"Símbolo",318,0,24,24,null,new Color32(233,211,174,255));
    iconoVineta.preserveAspect = true;
    LibroUI.Raya(panelVineta,275,13,36);
    LibroUI.Raya(panelVineta,349,13,36);
    textoVineta = LibroUI.Texto(panelVineta,"",0,24,660,40,24,new Color32(250,238,215,255),TMPro.TextAlignmentOptions.Center);
    var sombra = textoVineta.gameObject.AddComponent<UnityEngine.UI.Shadow>();
    sombra.effectColor = new Color(0,0,0,.9f);
    sombra.effectDistance = new Vector2(1,-2);
    return true;
  }

  void ActualizarAvisoRacion()
  {
    int zona = scAtributosZona ? scAtributosZona.ID : 0;
    if (zona != zonaAvisada) { LimpiarAvisoRacion(); zonaAvisada = zona; }
    if (startCampaniaEjecutado && zona > 0 && intTipoClima > 0)
    {
      if (ultimoClimaAvisado > 0 && ultimoClimaAvisado != intTipoClima && !IntroCampaniaActivaOPendiente)
        EncolarVineta(TipoVineta.Clima,intTipoClima,ultimoClimaAvisado);
      ultimoClimaAvisado = intTipoClima;
    }
    if (!vinetaVisible && vinetas.Count == 0) return;
    if (!goCanvas || !goCanvas.activeInHierarchy || IntroCampaniaActivaOPendiente
        || OpcionesCargarPlayerPrefsUI.HayAbierta || HayInteraccionTransitoriaActiva()
        || AvisoMuerteUI.Abierto || (scAdministradorEscenas && scAdministradorEscenas.escenaActual != 0)
        || (TryGetComponent<CampamentoDescanso>(out var descanso) && descanso.Reproduciendo)
        || (BattleManager.Instance && BattleManager.Instance.EntradaBatallaBloqueadaPorUI))
    {
      if (panelVineta) panelVineta.gameObject.SetActive(false);
      return;
    }
    if (!panelVineta && !CrearVineta()) return;
    if (!barraVineta || !barraVineta.gameObject.activeInHierarchy) { panelVineta.gameObject.SetActive(false); return; }
    if (!vinetaVisible)
    {
      vineta = vinetas.Dequeue();
      edadVineta = 0;
      vinetaVisible = true;
      string icono = vineta.tipo == TipoVineta.Noche ? "Margen/luna" : vineta.tipo == TipoVineta.Amanecer ? "Sol" : HudAscuaCampania.IconoTiempo(vineta.valor);
      iconoVineta.sprite = Resources.Load<Sprite>("Ascua/"+icono);
      textoVineta.text = vineta.tipo switch {
        TipoVineta.Noche => T("La noche cae sobre la caravana…","Night falls over the caravan…","A noite cai sobre a caravana…","夜幕笼罩了车队……"),
        TipoVineta.Amanecer when EsZonaSiempreNoche() => T($"Un nuevo día. La caravana consume <color=#D4A574>{vineta.valor} suministros</color>…",$"Another day. The caravan uses <color=#D4A574>{vineta.valor} supplies</color>…",$"Um novo dia. A caravana consome <color=#D4A574>{vineta.valor} suprimentos</color>…",$"新的一天，车队消耗了 <color=#D4A574>{vineta.valor} 份补给</color>……"),
        TipoVineta.Amanecer => T($"Amanece. La caravana consume <color=#D4A574>{vineta.valor} suministros</color>…",$"Dawn breaks. The caravan uses <color=#D4A574>{vineta.valor} supplies</color>…",$"Amanhece. A caravana consome <color=#D4A574>{vineta.valor} suprimentos</color>…",$"天亮了，车队消耗了 <color=#D4A574>{vineta.valor} 份补给</color>……"),
        _ => TextoClimaVineta(vineta.valor,vineta.anterior,zona)
      };
      panelVineta.SetAsLastSibling();
    }
    panelVineta.gameObject.SetActive(true);
    edadVineta += Time.unscaledDeltaTime;
    grupoVineta.alpha = Mathf.SmoothStep(0,1,edadVineta/.25f) * Mathf.SmoothStep(0,1,(DuracionVineta-edadVineta)/.55f);
    barraVineta.GetWorldCorners(esquinasVineta);
    var borde = raizVineta.InverseTransformPoint((esquinasVineta[0]+esquinasVineta[3])*.5f);
    var area = raizVineta.rect;
    panelVineta.localScale = Vector3.one * Mathf.Min(1.10f, area.width / 700f);
    panelVineta.localPosition = new Vector3(area.center.x,borde.y-MargenBajoCabecera,0);
    if (edadVineta >= DuracionVineta) { vinetaVisible = false; panelVineta.gameObject.SetActive(false); }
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
    if (comparar && MejorasCaravanaBalance.SelectorRacionesHabilitado)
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
    if (stock >= SuministrosPorDescarte)
      info += "\n" + Dorado(BitacoraTextos.T($"Clic para descartar {SuministrosPorDescarte}", $"Click to discard {SuministrosPorDescarte}", $"Clique para descartar {SuministrosPorDescarte}", $"点击丢弃 {SuministrosPorDescarte} 份"))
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
      if (pago > 0) CambiarMaterialesActuales(pago); // Solo pedidos abonados antes de este cambio.
      return;
    }

    if (!scMenuCaravana || MenuCaravana.NivelObra(this, obra) >= MenuCaravana.MaxTierMejoraCaravana) return;
    obrasEncargadas.Add(obra);
    obrasPagadas.Add(0);
  }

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

  // La vista de Descanso y el cobro recorren en el mismo orden. Si una obra no
  // alcanza, no consume saldo y no bloquea otra que sí se puede pagar.
  internal int CostoPendienteObra(int obra)
  {
    if (CostoPagadoObra(obra) > 0) return 0;
    return scMenuCaravana ? scMenuCaravana.CostoObra(obra) : -1;
  }

  internal static bool IntentarAsignarMaterialesObra(int costo, ref int saldo)
  {
    if (costo < 0 || costo > saldo) return false;
    saldo -= costo;
    return true;
  }

  internal void ResolverObrasEncargadas()
  {
    if (!scMenuCaravana || obrasEncargadas.Count == 0) return;
    if (estadosCaravana != null && estadosCaravana.DescansoActualImpideIniciarObras)
    {
      EscribirLog(BitacoraTextos.T("-Improductivos: las mejoras quedan pendientes.",
        "-Unproductive: upgrades stay queued.", "-Improdutivos: as melhorias continuam pendentes.",
        "-低效：升级仍待完成。"));
      return;
    }

    // Primero autoriza los cobros con el saldo real al final del descanso.
    int saldo = MaterialesActuales;
    for (int i = 0; i < obrasEncargadas.Count;)
    {
      int obra = obrasEncargadas[i];
      int pagado = obrasPagadas[i];
      if (MenuCaravana.NivelObra(this, obra) >= MenuCaravana.MaxTierMejoraCaravana)
      {
        obrasEncargadas.RemoveAt(i);
        obrasPagadas.RemoveAt(i);
        if (pagado > 0)
        {
          CambiarMaterialesActuales(pagado);
          saldo += pagado;
        }
        continue;
      }
      int costo = CostoPendienteObra(obra);
      if (!IntentarAsignarMaterialesObra(costo, ref saldo))
      {
        string nombre = MenuCaravana.NombreObra(obra);
        int faltan = costo - saldo;
        if (faltan > 0)
          EscribirLog(BitacoraTextos.T($"-{nombre}: faltan {faltan} materiales. La orden sigue pendiente.",
            $"-{nombre}: {faltan} materials short. Order stays queued.",
            $"-{nombre}: faltam {faltan} materiais. A encomenda continua pendente.",
            $"-{nombre}：还缺 {faltan} 份材料，委托保留。"));
        i++;
        continue;
      }
      obrasEncargadas.RemoveAt(i);
      obrasPagadas.RemoveAt(i);
      if (costo > 0) CambiarMaterialesActuales(-costo);
      obrasEnCurso.Add(obra);
      obrasEnCursoCosto.Add(pagado > 0 ? pagado : costo);
    }
  }

  internal int CantidadEncargosPendientes => obrasEncargadas.Count + obrasEnCurso.Count + mejorasSequitosEncargadas.Count;

  internal int ResolverEncargosAlTerminarDescanso()
  {
    ResolverObrasEncargadas();
    return CompletarObrasEnCurso() + ResolverMejorasSequitosEncargadas();
  }

  internal int ResolverEncargosAlTerminarPosada()
  {
    if (CantidadEncargosPendientes == 0 || descansoResultadosPendientes || descansoInterrumpidoPendiente)
      return 0;

    int nivelMercaderesAnterior = sequitoMercaderesTier;
    int completados;
    estadosCaravana?.IniciarDescansoActual();
    try
    {
      completados = ResolverEncargosAlTerminarDescanso();
    }
    finally
    {
      estadosCaravana?.FinalizarDescansoActual();
    }

    if (sequitoMercaderesTier != nivelMercaderesAnterior && scSequitoMercaderes)
      scSequitoMercaderes.GenerarItemsVendidos();
    return completados;
  }

  // Al terminar el descanso: las obras en curso suben un nivel.
  internal int CompletarObrasEnCurso()
  {
    int completadas = 0;

    for (int i = 0; i < obrasEnCurso.Count; i++)
    {
      int obra = obrasEnCurso[i];
      int costo = i < obrasEnCursoCosto.Count ? obrasEnCursoCosto[i] : 0;
      int nivelAnterior = MenuCaravana.NivelObra(this, obra);
      if (scMenuCaravana == null || !scMenuCaravana.CompletarObra(obra, costo)) { continue; }

      completadas++;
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
    return completadas;
  }

  internal const int MejoraCuranderos = 2;
  internal const int MejoraMercaderes = 3;
  internal readonly List<int> mejorasSequitosEncargadas = new List<int>();

  internal bool MejoraSequitoEncargada(int id) => mejorasSequitosEncargadas.Contains(id);

  internal void CancelarMejoraSequito(int id) => mejorasSequitosEncargadas.Remove(id);

  internal void AlternarMejoraSequito(int id)
  {
    if (mejorasSequitosEncargadas.Remove(id)) return;
    if (CostoPendienteMejoraSequito(id) >= 0) mejorasSequitosEncargadas.Add(id);
  }

  internal int NivelMejoraSequito(int id) => id == MejoraCuranderos
    ? SistemaHeridasCampania.TierCuranderos(this) : Mathf.Clamp(sequitoMercaderesTier, 0, 3);

  internal int CostoPendienteMejoraSequito(int id)
  {
    if (id != MejoraCuranderos && id != MejoraMercaderes || !scMenuSequito || !scMenuSequito.TieneSequito(id))
      return -1;
    int nivel = NivelMejoraSequito(id);
    if (id == MejoraCuranderos)
      return nivel < SistemaHeridasCampania.TierMaximoCuranderos ? SequitoCuranderos.Costo(this) : -1;
    return nivel < 3 ? SequitoMercaderes.CostoMejoraTiendas(nivel) : -1;
  }

  internal static string NombreMejoraSequito(int id) => id == MejoraCuranderos
    ? BitacoraTextos.T("Curanderos", "Healers", "Curandeiros", "治疗师")
    : BitacoraTextos.T("Mercaderes", "Merchants", "Mercadores", "商人");

  internal int ResolverMejorasSequitosEncargadas()
  {
    if (estadosCaravana != null && estadosCaravana.DescansoActualImpideIniciarObras)
    {
      if (mejorasSequitosEncargadas.Count > 0 && obrasEncargadas.Count == 0)
        EscribirLog(BitacoraTextos.T("-Improductivos: las mejoras quedan pendientes.",
          "-Unproductive: upgrades stay queued.", "-Improdutivos: as melhorias continuam pendentes.", "-怠工：升级订单继续等待。"));
      return 0;
    }

    int completadas = 0;
    int saldo = GetMaterialesActuales();
    for (int i = 0; i < mejorasSequitosEncargadas.Count;)
    {
      int id = mejorasSequitosEncargadas[i];
      int costo = CostoPendienteMejoraSequito(id);
      if (costo < 0)
      {
        mejorasSequitosEncargadas.RemoveAt(i);
        continue;
      }
      string nombre = NombreMejoraSequito(id);
      if (!IntentarAsignarMaterialesObra(costo, ref saldo))
      {
        EscribirLog(BitacoraTextos.T(
          $"-{nombre}: faltan materiales; la mejora sigue pendiente.",
          $"-{nombre}: not enough materials; the upgrade stays queued.",
          $"-{nombre}: faltam materiais; a melhoria continua pendente.",
          $"-{nombre}：材料不足，升级仍在等待。"));
        i++;
        continue;
      }
      mejorasSequitosEncargadas.RemoveAt(i);
      CambiarMaterialesActuales(-costo);
      if (id == MejoraCuranderos) sequitoCuranderosMejoraCuracion += 0.05f;
      else sequitoMercaderesTier++;
      completadas++;
      int nivel = NivelMejoraSequito(id);
      libroObras.Insert(0, BitacoraTextos.T("Día ", "Day ", "Dia ", "第 ") + numeroTurno + "   ·   " + nombre
        + " " + MenuDescansoVista.NivelRomanoObra(nivel));
      EscribirLog(BitacoraTextos.T(
        $"-{nombre}: mejora completada por {costo} materiales.",
        $"-{nombre}: upgrade completed for {costo} materials.",
        $"-{nombre}: melhoria concluída por {costo} materiais.",
        $"-{nombre}：消耗 {costo} 材料完成升级。"));
    }
    return completadas;
  }

  void GuardarObrasCaravana(CampaignSaveData data)
  {
    data.mejorasSequitosEncargadas = new List<int>(mejorasSequitosEncargadas);
    data.obrasCaravanaEncargadas = new List<int>(obrasEncargadas);
    data.obrasCaravanaPagadas = new List<int>(obrasPagadas);
    data.obrasCaravanaEnCurso = new List<int>(obrasEnCurso);
    data.obrasCaravanaCostoEnCurso = new List<int>(obrasEnCursoCosto);
    data.bajasRaciones = BajasRaciones;
  }

  // data null = campaña nueva.
  void CargarObrasCaravana(CampaignSaveData data)
  {
    mejorasSequitosEncargadas.Clear();
    if (data?.mejorasSequitosEncargadas != null)
      foreach (int id in data.mejorasSequitosEncargadas)
        if ((id == MejoraCuranderos || id == MejoraMercaderes) && !MejoraSequitoEncargada(id))
          mejorasSequitosEncargadas.Add(id);
    obrasEncargadas.Clear();
    obrasPagadas.Clear();
    obrasEnCurso.Clear();
    obrasEnCursoCosto.Clear();
    bajasRaciones = MejorasCaravanaBalance.SelectorRacionesHabilitado && data != null && data.bajasRaciones;
    if (data == null) { return; }
    var pedidos = data.obrasCaravanaEncargadas;
    var pagos = data.obrasCaravanaPagadas;
    if (pedidos != null)
    {
      for (int i = 0; i < pedidos.Count; i++)
      {
        int id = pedidos[i];
        if (id < 0 || id > MenuCaravana.ObraDefensas ||
            ObraEncargada(id) || data.obrasCaravanaEnCurso?.Contains(id) == true) continue;
        obrasEncargadas.Add(id);
        obrasPagadas.Add(pagos != null && i < pagos.Count ? Mathf.Max(0, pagos[i]) : 0);
      }
    }
    if (data.obrasCaravanaEnCurso != null) { obrasEnCurso.AddRange(data.obrasCaravanaEnCurso); }
    if (data.obrasCaravanaCostoEnCurso != null) { obrasEnCursoCosto.AddRange(data.obrasCaravanaCostoEnCurso); }
  }
}
