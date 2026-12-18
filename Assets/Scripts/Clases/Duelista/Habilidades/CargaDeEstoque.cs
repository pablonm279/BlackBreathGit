using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class CargaDeEstoque : Habilidad
{
    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaqueBase;
    [SerializeField] private int bonusAtaquePorCasilla;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int bonusDanioBase;
    [SerializeField] private int bonusDanioNivel2;
    [SerializeField] private int bonusDanioPorCasilla;
    [SerializeField] private int bonusDanioPorCasillaNivel5;
    [SerializeField] private int criticoRangoHab;
    [SerializeField] private int tipoDanio;

    private Casilla origen;
    private int casillasAvanzadasUltimoUso;

    // Recorrido visual por la fila (como la Embestida del Faagdan, pero mas sutil y rapido).
    private const float VelocidadIdaEnCasillas = 15f;
    private const float DuracionMinIda = 0.34f;
    private const float DuracionMaxIda = 0.44f;
    private const float VelocidadVueltaEnCasillas = 14f;
    private const float DuracionMinVuelta = 0.35f;
    private const float DuracionMaxVuelta = 0.43f;
    private const float MargenAntesDelUltimoObjetivoEnCasillas = 0.45f;
    private const int PausaAntesDeRecorrerMs = 75;
    private const int PausaAntesDelCorteMs = 90;
    private const int PausaTrasCorteMs = 160;
    private const int PausaTrasVueltaMs = 120;
    private Vector3 posicionInicioCarga;
    private bool tienePosicionInicioCarga;
    private Vector3 posicionAntesDelRecorrido;
    private Vector3 posicionFinalRecorrido;
    private bool recorridoEnCurso;
    private CorteFilaEstoqueFx corteFila;
    private UnidadPoseController poseRecorrido;
    private UnidadAnimacionIlustrada ilustracionRecorrido;
    private readonly List<Unidad> lObjetivosPosibles = new List<Unidad>();


    public override void Awake()
    {
        nombre = "Carga de Estoque";
        IDenClase = 3;
        costoAP = 4;
        if (NIVEL == 4)
        {
            costoAP -= 1;
        }
        costoPM = 0;
        Usuario = gameObject;
        scEstaUnidad = Usuario.GetComponent<Unidad>();
        esZonal = true;
        enArea = 0;
        esforzable = 1;
        esCargable = false;
        esMelee = true;
        esHostil = true;
        cooldownMax = 2; //2
        bAfectaObstaculos = false;
        targetEspecial = 1;
        fuerzaPoseAtaque = true;

        bonusAtaqueBase = 0;
        bonusAtaquePorCasilla = 2;
        XdDanio = 1;
        daniodX = 8;
        bonusDanioBase = 5;
        bonusDanioNivel2 = NIVEL > 1 ? 3 : 0;
        bonusDanioPorCasilla = 3;
        bonusDanioPorCasillaNivel5 = NIVEL == 5 ? 2 : 0;
        criticoRangoHab = 0;
        tipoDanio = 2;

        imHab = Resources.Load<Sprite>("imHab/Duelista_CargaDeEstoque");
        if (imHab == null)
        {
            imHab = Resources.Load<Sprite>("imHab/Duelista_habilidad");
        }

        ActualizarDescripcion();
        tipoPorcentaje = 2;
    }


    public override void ActualizarDescripcion()
    {
        bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
        bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
        var statsUI = ObtenerStatsDescripcionUI();

        int agilidadActual = statsUI.Agilidad;
        int ataqueActual = statsUI.Ataque;
        int criticoBaseMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
        int criticoPorcentaje = Mathf.Clamp(21 - criticoBaseMin, 0, 20) * 5;
        int danioPorCasillaActual = bonusDanioPorCasilla + bonusDanioPorCasillaNivel5;
        string rangoDanio = FormatearRangoDados(1, 8, bonusDanioBase + bonusDanioNivel2);

        string tituloEs = "Carga de Estoque I";
        string tituloEn = "Estoc Charge I";
        string tituloPt = "Carga de Estoque I";
        if (NIVEL == 2) { tituloEs = "Carga de Estoque II"; tituloEn = "Estoc Charge II"; tituloPt = "Carga de Estoque II"; }
        if (NIVEL == 3) { tituloEs = "Carga de Estoque III"; tituloEn = "Estoc Charge III"; tituloPt = "Carga de Estoque III"; }
        if (NIVEL == 4) { tituloEs = "Carga de Estoque IV a"; tituloEn = "Estoc Charge IV a"; tituloPt = "Carga de Estoque IV a"; }
        if (NIVEL == 5) { tituloEs = "Carga de Estoque IV b"; tituloEn = "Estoc Charge IV b"; tituloPt = "Carga de Estoque IV b"; }

        string colorTitulo = "#5dade2";
        string colorEncabezado = "#44d3ec";
        string colorAgilidad = "#7fa35a";
        string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
        string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
        string costoSuperior = $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}";
        string atributo = esIngles
            ? $"<color={colorAgilidad}>Agility ({agilidadActual})</color>"
            : esPortugues
                ? $"<color={colorAgilidad}>Agilidade ({agilidadActual})</color>"
                : $"<color={colorAgilidad}>Agilidad ({agilidadActual})</color>";
        string bonusTirada = TextoModificadorDescripcion(ataqueActual) + TextoModificadorDescripcion(bonusAtaqueBase);

        string reglaCruceEn = NIVEL > 2 ? "cannot cross obstacles; can cross allies" : "cannot cross obstacles or allies";
        string reglaCrucePt = NIVEL > 2 ? "nao pode atravessar obstáculos; pode atravessar aliados" : "nao pode atravessar obstáculos nem aliados";
        string reglaCruceEs = NIVEL > 2 ? "no puede atravesar obstáculos; puede atravesar aliados" : "no puede atravesar obstáculos ni aliados";

        string rangoT = TerminoDescripcion("dice:1:8", rangoDanio);
        string valorAgilT = TerminoDescripcion(TerminoDescripcionId.ValorAtributo, agilidadActual.ToString());

        if (esIngles)
        {
            string agilidad = TerminoDescripcion(TerminoDescripcionId.Agilidad, "Agility") + $" ({valorAgilT})";
            string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
            string danioPerforante = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "Piercing damage", "dano_perforante");
            string proximaMejora = null;
            if (DebeMostrarProximaMejoraDescripcion())
            {
                if (NIVEL < 2) proximaMejora = "+3 damage.";
                else if (NIVEL == 2) proximaMejora = "Can cross allies.";
                else if (NIVEL == 3) proximaMejora = "Option A: -1 AP cost. Option B: +2 damage per tile advanced.";
            }

            txtDescripcion = ConstruirDescripcionGrilla(
                tituloEn,
                "Charges through enemies in the same row.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Danio, $"{rangoT} + {agilidad} + {danioPorCasillaActual} per tile advanced {danioPerforante}"),
                    FilaGrilla(EtiquetaGrilla.Objetivo, "All enemies in 1 row"),
                    FilaGrilla(EtiquetaGrilla.Efecto, "Moves to the front column and attacks each target"),
                    FilaGrilla(EtiquetaGrilla.Trayecto, NIVEL > 2 ? "Can cross allies, but not obstacles" : "Cannot cross allies or obstacles"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.TiradaAtaque, $"1d20 + {agilidad}{bonusTirada} + {bonusAtaquePorCasilla} per tile advanced vs {defensa}"),
                    FilaCriticoPifiaGrilla(criticoPorcentaje),
                    HuecoGrilla(),
                    FilaEsfuerzoGrilla(esforzable)
                },
                mostrarIconoMelee: true,
                proximaMejora: proximaMejora);
            return;
        }
        if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
        {
            string tituloZh = "刺剑冲锋 I";
            if (NIVEL == 2) { tituloZh = "刺剑冲锋 II"; }
            if (NIVEL == 3) { tituloZh = "刺剑冲锋 III"; }
            if (NIVEL == 4) { tituloZh = "刺剑冲锋 IV a"; }
            if (NIVEL == 5) { tituloZh = "刺剑冲锋 IV b"; }

            string agiZh = TerminoDescripcion(TerminoDescripcionId.Agilidad, "敏捷") + $" ({valorAgilT})";
            string defZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
            string danoZh = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "穿刺伤害", "dano_perforante");
            string proxZh = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? "伤害 +3。"
                : NIVEL == 2 ? "可以穿过友军。"
                : NIVEL == 3 ? "选项A：行动点消耗 -1。选项B：每前进一格伤害 +2。"
                : null;
            txtDescripcion = ConstruirDescripcionGrilla(
                tituloZh,
                "冲向同一行中的敌人并将其贯穿。",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Danio, $"{rangoT} + {agiZh} + 每前进一格 {danioPorCasillaActual} {danoZh}"),
                    FilaGrilla(EtiquetaGrilla.Objetivo, "同一行的所有敌人"),
                    FilaGrilla(EtiquetaGrilla.Efecto, "移动到最前排，并攻击每个目标"),
                    FilaGrilla(EtiquetaGrilla.Trayecto, NIVEL > 2 ? "可以穿过友军，但不能穿过障碍物" : "不能穿过友军或障碍物"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.TiradaAtaque, $"1d20 + {agiZh}{bonusTirada} + 每前进一格 {bonusAtaquePorCasilla} 对抗{defZh}"),
                    FilaCriticoPifiaGrilla(criticoPorcentaje),
                    HuecoGrilla(),
                    FilaEsfuerzoGrilla(esforzable)
                },
                mostrarIconoMelee: true,
                proximaMejora: proxZh);
            return;
        }
        if (esPortugues)
        {
            string agi = TerminoDescripcion(TerminoDescripcionId.Agilidad, "Agilidade") + $" ({valorAgilT})";
            string def = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
            string dano = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "dano Perfurante", "dano_perforante");
            string prox = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? "Próximo nível: +3 de dano."
                : NIVEL == 2 ? "Próximo nível: pode atravessar aliados."
                : NIVEL == 3 ? "Opção A: -1 de custo de AP. Opção B: +2 de dano por casa avançada."
                : null;
            txtDescripcion = ConstruirDescripcionGrilla(
                tituloPt,
                "Avança através de inimigos na mesma fileira.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Danio, $"{rangoT} + {agi} + {danioPorCasillaActual} por casa avançada {dano}"),
                    FilaGrilla(EtiquetaGrilla.Objetivo, "Todos os inimigos em 1 fileira"),
                    FilaGrilla(EtiquetaGrilla.Efecto, "Move-se para a coluna frontal e ataca cada alvo"),
                    FilaGrilla(EtiquetaGrilla.Trayecto, NIVEL > 2 ? "Pode atravessar aliados, mas não obstáculos" : "Não pode atravessar aliados nem obstáculos"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.TiradaAtaque, $"1d20 + {agi}{bonusTirada} + {bonusAtaquePorCasilla} por casa avançada vs {def}"),
                    FilaCriticoPifiaGrilla(criticoPorcentaje),
                    HuecoGrilla(),
                    FilaEsfuerzoGrilla(esforzable)
                },
                mostrarIconoMelee: true,
                proximaMejora: prox);
            return;
        }
        {
            string agi = TerminoDescripcion(TerminoDescripcionId.Agilidad, "Agilidad") + $" ({valorAgilT})";
            string def = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa");
            string dano = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "daño Perforante", "dano_perforante");
            string prox = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? "Próximo nivel: +3 de daño."
                : NIVEL == 2 ? "Próximo nivel: puede atravesar aliados."
                : NIVEL == 3 ? "Opción A: -1 de costo de AP. Opción B: +2 de daño por casilla avanzada."
                : null;
            txtDescripcion = ConstruirDescripcionGrilla(
                tituloEs,
                "Carga a través de los enemigos de la misma fila.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Danio, $"{rangoT} + {agi} + {danioPorCasillaActual} por casilla avanzada {dano}"),
                    FilaGrilla(EtiquetaGrilla.Objetivo, "Todos los enemigos en 1 fila"),
                    FilaGrilla(EtiquetaGrilla.Efecto, "Se mueve a la columna frontal y ataca a cada objetivo"),
                    FilaGrilla(EtiquetaGrilla.Trayecto, NIVEL > 2 ? "Puede atravesar aliados, pero no obstáculos" : "No puede atravesar aliados ni obstáculos"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.TiradaAtaque, $"1d20 + {agi}{bonusTirada} + {bonusAtaquePorCasilla} por casilla avanzada vs {def}"),
                    FilaCriticoPifiaGrilla(criticoPorcentaje),
                    HuecoGrilla(),
                    FilaEsfuerzoGrilla(esforzable)
                },
                mostrarIconoMelee: true,
                proximaMejora: prox);
            return;
        }

        string cuerpo = "";
        if (esIngles)
        {
            cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Melee row attack\n";
            cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> enemies on the same row\n";
            cuerpo += $"<color={colorEncabezado}><b>Cast rule:</b></color> {reglaCruceEn}\n";
            cuerpo += $"<color={colorEncabezado}><b>Roll:</b></color> 1d20 + {atributo}{bonusTirada} + {bonusAtaquePorCasilla} per tile advanced vs Defense\n";
            cuerpo += $"<color={colorEncabezado}><b>Fumble:</b></color> 5%   <color={colorEncabezado}><b>Crit:</b></color> {criticoPorcentaje}%\n";
            cuerpo += $"<color={colorEncabezado}><b>Damage:</b></color> {rangoDanio} + {atributo} + {danioPorCasillaActual} per tile advanced. <color={colorEncabezado}><b>Type:</b></color> Piercing\n";
            cuerpo += $"<color={colorEncabezado}><b>Effortable:</b></color> yes ({esforzable})";
        }
        else if (esPortugues)
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Ataque melee em linha\n";
            cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> inimigos na mesma linha\n";
            cuerpo += $"<color={colorEncabezado}><b>Regra de uso:</b></color> {reglaCrucePt}\n";
            cuerpo += $"<color={colorEncabezado}><b>Rolagem:</b></color> 1d20 + {atributo}{bonusTirada} + {bonusAtaquePorCasilla} por casa avancada vs Defesa\n";
            cuerpo += $"<color={colorEncabezado}><b>Falha critica:</b></color> 5%   <color={colorEncabezado}><b>Critico:</b></color> {criticoPorcentaje}%\n";
            cuerpo += $"<color={colorEncabezado}><b>Dano:</b></color> {rangoDanio} + {atributo} + {danioPorCasillaActual} por casa avancada. <color={colorEncabezado}><b>Tipo:</b></color> Perfurante\n";
            cuerpo += $"<color={colorEncabezado}><b>Esforcavel:</b></color> sim ({esforzable})";
        }
        else
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Ataque melee en fila\n";
            cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> enemigos en la misma fila\n";
            cuerpo += $"<color={colorEncabezado}><b>Regla de uso:</b></color> {reglaCruceEs}\n";
            cuerpo += $"<color={colorEncabezado}><b>Tirada:</b></color> 1d20 + {atributo}{bonusTirada} + {bonusAtaquePorCasilla} por casilla avanzada vs Defensa\n";
            cuerpo += $"<color={colorEncabezado}><b>Pifia:</b></color> 5%   <color={colorEncabezado}><b>Crítico:</b></color> {criticoPorcentaje}%\n";
            cuerpo += $"<color={colorEncabezado}><b>Daño:</b></color> {rangoDanio} + {atributo} + {danioPorCasillaActual} por casilla avanzada. <color={colorEncabezado}><b>Tipo:</b></color> Perforante\n";
            cuerpo += $"<color={colorEncabezado}><b>Esforzable:</b></color> si ({esforzable})";
        }

        string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
        string subtitulo = esIngles
            ? "Charges to the front tile and pierce the enemies in the row."
            : esPortugues
                ? "Avanca para a casa da frente e perfura os inimigos na linha."
                : "Carga hacia la casilla del frente y atraviesa los enemigos en la fila.";

        txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n";
        txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
        txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
        txtDescripcion += cuerpo;

        bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
        if (!mostrarProximoNivel) { return; }

        if (esIngles)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +3 damage.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: can cross allies.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (-1 AP Cost) or Option B (+2 damage per tile advanced).</color>"; }
        }
        else if (esPortugues)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +3 de dano.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: pode atravessar aliados.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (-1 custo de AP) ou Opcao B (+2 de dano por casa avancada).</color>"; }
        }
        else
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +3 de daño.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: puede atravesar aliados.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (-1 costo AP) u Opción B (+2 de daño por casilla avanzada).</color>"; }
        }
    }

    private string TextoModificadorDescripcion(int valor)
    {
        if (valor > 0) { return $" + {valor}"; }
        if (valor < 0) { return $" - {Mathf.Abs(valor)}"; }
        return "";
    }
    public bool PuedeActivarseDesdePosicionActual(out string motivo)
    {
        motivo = string.Empty;

        if (BattleManager.Instance == null || scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
        {
            return true;
        }

        if (!HayEnemigosEnFilaActual())
        {
            motivo = "No hay enemigos en la fila";
            return false;
        }

        if (!TryResolverMovimiento(out _, out _, out _, out motivo))
        {
            return false;
        }

        return true;
    }


    public override void Activar()
    {
        origen = scEstaUnidad.CasillaPosicion;
        if (!PuedeActivarseDesdePosicionActual(out string motivo))
        {
            CancelarSeleccion();
            _ = scEstaUnidad?.GenerarTextoFlotante(TRADU.i.Traducir(motivo), Color.gray, FloatingTextContext.Generic);
            return;
        }

        ObtenerObjetivos();
        if (lObjetivosPosibles.Count == 0)
        {
            CancelarSeleccion();
            _ = scEstaUnidad?.GenerarTextoFlotante(TRADU.i.Traducir("No hay enemigos en la fila"), Color.gray, FloatingTextContext.Generic);
            return;
        }

        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;
    }


    protected override async Task ResolverInterno(List<object> Objetivos, Casilla casillaOrigenTrampas)
    {
        BattleManager.Instance?.OcultarPanelDescripcionHabilidad(this, true);

        if (BattleManager.Instance == null || scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
        {
            CancelarSeleccion();
            return;
        }

        if (!TryResolverMovimiento(out Casilla destinoDuelista, out Casilla destinoAliado, out Unidad aliadoADesplazar, out string motivo))
        {
            CancelarSeleccion();
            _ = scEstaUnidad.GenerarTextoFlotante(TRADU.i.Traducir(motivo), Color.gray, FloatingTextContext.Generic);
            return;
        }

        BattleManager.Instance.bOcupado = true;

        try
        {
            Casilla origenMovimiento = scEstaUnidad.CasillaPosicion;
            posicionInicioCarga = scEstaUnidad.transform.position;
            tienePosicionInicioCarga = true;
            casillasAvanzadasUltimoUso = Mathf.Max(0, destinoDuelista != null ? destinoDuelista.posX - origenMovimiento.posX : 0);

            if (aliadoADesplazar != null && destinoAliado != null)
            {
                aliadoADesplazar.CasillaForzadoaMover = destinoAliado;
                aliadoADesplazar.CasillaDeseadaMov = null;
            }

            if (destinoDuelista != null && destinoDuelista != scEstaUnidad.CasillaPosicion)
            {
                scEstaUnidad.CasillaForzadoaMover = destinoDuelista;
                scEstaUnidad.CasillaDeseadaMov = null;
                scEstaUnidad.ForzarSiguienteMovimientoForzadoInmediato();
                await EsperarMovimientoForzadoAsync(scEstaUnidad, aliadoADesplazar);
            }

            List<object> objetivosFila = RecolectarObjetivosFilaActual();
            if (objetivosFila.Count == 0)
            {
                CancelarSeleccion();
                return;
            }

            bool esMeleeOriginal = esMelee;
            esMelee = false;
            try
            {
                await base.ResolverInterno(objetivosFila, casillaOrigenTrampas);
            }
            finally
            {
                esMelee = esMeleeOriginal;
            }
        }
        finally
        {
            RestaurarRecorrido();
            tienePosicionInicioCarga = false;
            casillasAvanzadasUltimoUso = 0;
            if (BattleManager.Instance != null && !BattleManager.Instance.bOcupado)
            {
                BattleManager.Instance.bOcupado = false;
            }
        }
    }

    protected override async Task EsperarPreImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        if (!TryObtenerDestinoRecorrido(objetivos, out Vector3 destino))
        {
            var pose = scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null;
            int ms = MeleeTimingUtility.CalcularPreImpactoMs(pose);
            if (ms > 0) { await BattleManager.DelayCombateAsync(ms); }
            return;
        }

        // El trazo acompaña el estoque y se enciende al terminar la pasada.
        Transform tr = scEstaUnidad.transform;
        Vector3 origenRecorrido = tr.position;
        posicionAntesDelRecorrido = origenRecorrido;
        posicionFinalRecorrido = origenRecorrido;
        recorridoEnCurso = true;

        float intensidad = IntensidadCorte();
        Vector3 alturaCorte = VfxKit.Pecho(scEstaUnidad, 0.45f) - VfxKit.Pies(scEstaUnidad);
        Vector3 inicioLinea = (tienePosicionInicioCarga ? posicionInicioCarga : origenRecorrido) + alturaCorte;

        scEstaUnidad.IniciarPoseAtaqueSostenida(true);
        DuelistaVfx.ArranqueCargaDeEstoque(scEstaUnidad, intensidad * 0.65f);
        await BattleManager.DelayCombateAsync(PausaAntesDeRecorrerMs);

        UnidadPoseController controlador = scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null;
        UnidadAnimacionIlustrada ilustracion = controlador != null && controlador.targetImage != null
            ? controlador.targetImage.GetComponent<UnidadAnimacionIlustrada>() : null;
        Sprite pasada = ilustracion != null ? ilustracion.PosePasadaEstocada : null;
        if (pasada != null)
        {
            poseRecorrido = controlador;
            ilustracionRecorrido = ilustracion;
            poseRecorrido.EnterSkillPoseHold(pasada);
            ilustracionRecorrido.AvanceDuelista("Carga", .16f);
        }

        Vector3 puntaInicial = ilustracionRecorrido != null
            ? ilustracionRecorrido.PuntaPasadaEstocada() : origenRecorrido + alturaCorte;
        corteFila = DuelistaVfx.IniciarCorteFila(ilustracionRecorrido != null ? puntaInicial : inicioLinea, intensidad * 0.65f);
        corteFila.Seguir(puntaInicial);
        float cas = VfxKit.Cas;
        float duracionIda = Mathf.Clamp(Vector3.Distance(origenRecorrido, destino) / Mathf.Max(0.01f, cas * VelocidadIdaEnCasillas), DuracionMinIda, DuracionMaxIda);
        await AnimarRecorridoAsync(tr, origenRecorrido, destino, duracionIda, true, alturaCorte);

        await BattleManager.DelayCombateAsync(PausaAntesDelCorteMs);
        if (corteFila != null)
        {
            Vector3 puntaFinal = ilustracionRecorrido != null
                ? ilustracionRecorrido.PuntaPasadaEstocada() : destino + alturaCorte;
            corteFila.Cortar(puntaFinal);
            corteFila = null;
        }
    }

    protected override async Task EsperarPostImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        if (!recorridoEnCurso || scEstaUnidad == null || scEstaUnidad.transform == null)
        {
            var pose = scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null;
            int ms = MeleeTimingUtility.CalcularPostImpactoMs(pose);
            if (ms > 0) { await BattleManager.DelayCombateAsync(ms); }
            return;
        }

        await BattleManager.DelayCombateAsync(PausaTrasCorteMs);

        if (scEstaUnidad != null && scEstaUnidad.transform != null)
        {
            Transform tr = scEstaUnidad.transform;
            Vector3 desde = posicionFinalRecorrido;
            // Mantener la pose de pasada evita el salto de apoyo al invertir el trayecto.
            float cas = VfxKit.Cas;
            float duracionVuelta = Mathf.Clamp(Vector3.Distance(desde, posicionAntesDelRecorrido) / Mathf.Max(0.01f, cas * VelocidadVueltaEnCasillas), DuracionMinVuelta, DuracionMaxVuelta);
            await AnimarRecorridoAsync(tr, desde, posicionAntesDelRecorrido, duracionVuelta, false, Vector3.zero);
        }

        RestaurarRecorrido();
        await BattleManager.DelayCombateAsync(PausaTrasVueltaMs);
    }

    // 0 sin avanzar, 1 con 3 casillas avanzadas: el corte crece con el recorrido (igual que el daño).
    private float IntensidadCorte()
    {
        return Mathf.Clamp01(casillasAvanzadasUltimoUso / 3f);
    }

    // Termina antes del último blanco, sobre el mismo eje horizontal de salida.
    private bool TryObtenerDestinoRecorrido(List<object> objetivos, out Vector3 destino)
    {
        destino = Vector3.zero;
        if (scEstaUnidad == null || objetivos == null)
        {
            return false;
        }

        Vector3 origenRecorrido = scEstaUnidad.transform.position;
        float avanceX = 0f;
        foreach (object objetivo in objetivos)
        {
            if (objetivo is Unidad unidad && unidad != null && unidad.CasillaPosicion != null)
            {
                float distanciaX = unidad.CasillaPosicion.transform.position.x - origenRecorrido.x;
                if (Mathf.Abs(distanciaX) > Mathf.Abs(avanceX)) avanceX = distanciaX;
            }
        }

        float distancia = Mathf.Abs(avanceX);
        if (distancia <= 0.01f) return false;

        float margen = Mathf.Min(VfxKit.Cas * MargenAntesDelUltimoObjetivoEnCasillas, distancia * 0.35f);
        destino = origenRecorrido + Vector3.right * (Mathf.Sign(avanceX) * (distancia - margen));
        return true;
    }

    private async Task AnimarRecorridoAsync(Transform unidadTransform, Vector3 desde, Vector3 hacia, float duracion, bool esIda, Vector3 alturaCorte)
    {
        if (unidadTransform == null)
        {
            return;
        }

        float tiempo = 0f;
        while (tiempo < duracion)
        {
            if (unidadTransform == null)
            {
                return;
            }

            if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva)
            {
                await Task.Yield();
                continue;
            }

            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);
            float curva = Mathf.SmoothStep(0f, 1f, t);
            Vector3 posicion = Vector3.Lerp(desde, hacia, curva);
            ilustracionRecorrido?.AvanceDuelista("Carga", esIda ? Mathf.Lerp(.16f, .46f, t) : Mathf.Lerp(.56f, 1f, t));
            ColocarRecorrido(unidadTransform, posicion);

            if (esIda && corteFila != null)
            {
                corteFila.Seguir(ilustracionRecorrido != null
                    ? ilustracionRecorrido.PuntaPasadaEstocada() : posicion + alturaCorte);
            }

            await Task.Yield();
        }

        if (unidadTransform != null)
        {
            ColocarRecorrido(unidadTransform, hacia);
        }
    }

    private void ColocarRecorrido(Transform unidadTransform, Vector3 posicion)
    {
        posicionFinalRecorrido = posicion;
        if (ilustracionRecorrido != null)
            ilustracionRecorrido.DesplazarPose(posicion - posicionAntesDelRecorrido);
        else
            unidadTransform.position = posicion;
    }

    // Deja a la Duelista en su casilla y apaga el trazo si algo corto la secuencia.
    private void RestaurarRecorrido()
    {
        if (corteFila != null)
        {
            Destroy(corteFila.gameObject);
            corteFila = null;
        }

        if (!recorridoEnCurso)
        {
            return;
        }

        recorridoEnCurso = false;
        if (ilustracionRecorrido != null) ilustracionRecorrido.DesplazarPose(Vector3.zero);
        if (poseRecorrido != null) poseRecorrido.ExitPoseHold(false);
        bool movioRaiz = ilustracionRecorrido == null;
        ilustracionRecorrido = null;
        poseRecorrido = null;
        if (scEstaUnidad != null && scEstaUnidad.transform != null)
        {
            if (movioRaiz) scEstaUnidad.transform.position = posicionAntesDelRecorrido;
            scEstaUnidad.FinalizarPoseAtaqueSostenida();
        }
    }

     void VFXAplicar(GameObject objetivo)
    {
        VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_CargaDeEstoque");
        if (VFXenObjetivo == null)
        {
            return;
        }

        GameObject vfx = Instantiate(VFXenObjetivo, objetivo.transform.position, Quaternion.identity);
        AudioDuelista.SoloImagen(vfx);
        vfx.transform.parent = objetivo.transform;

        Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
        RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
    {
        if (obj is not Unidad objetivo)
        {
            return;
        }

        float defensaObjetivo = objetivo.ObtenerdefensaActual();
        float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
        int bonusAtaqueTotal = bonusAtaqueBase + bonusAtaquePorCasilla * casillasAvanzadasUltimoUso;
        int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarAgilidad, bonusAtaqueTotal, criticoRango, objetivo, 0);
        AudioDuelista.Impacto("Corte", resultadoTirada);
        if (ilustracionRecorrido != null && resultadoTirada > 0)
            DuelistaVfx.ContactoEstocada(VfxKit.Pecho(objetivo, 0.55f), resultadoTirada == 3, 0.75f);
        else
            DuelistaVfx.CargaDeEstoque(scEstaUnidad, objetivo, resultadoTirada);

        if (resultadoTirada == -1)
        {
            objetivo.FalloAtaqueRecibido(scEstaUnidad, true);
            scEstaUnidad.EstablecerAPActualA(0);
        }
        else if (resultadoTirada == 0)
        {
            objetivo.FalloAtaqueRecibido(scEstaUnidad, true);
        }
        else
        {
            ClaseDuelista duelista = scEstaUnidad as ClaseDuelista;
            int bonusDanioPorcentajeDanza = duelista != null ? duelista.ObtenerBonusDanioPorcentajeDanzaDelEstoque(objetivo) : 0;
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX)
              + bonusDanioBase
              + bonusDanioNivel2
              + scEstaUnidad.mod_CarAgilidad
              + (bonusDanioPorCasilla + bonusDanioPorCasillaNivel5) * casillasAvanzadasUltimoUso;

            danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje + bonusDanioPorcentajeDanza);

            if (resultadoTirada == 1)
            {
                danio -= danio / 2f;
                objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
            }
            else if (resultadoTirada == 2)
            {
                objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
            }
            else if (resultadoTirada == 3)
            {
                objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
            }

            if (ilustracionRecorrido == null) VFXAplicar(objetivo.gameObject);
        }

        objetivo.AplicarDebuffPorAtaquesreiterados(1);
    }

    private void ObtenerObjetivos()
    {
        lObjetivosPosibles.Clear();
        lCasillasafectadas.Clear();

        if (origen == null)
        {
            return;
        }

        List<Casilla> casillasFila = origen.ObtenerCasillasRango(6, 0);
        foreach (Casilla casilla in casillasFila)
        {
            lCasillasafectadas.Add(casilla);
            casilla.ActivarCapaColorRojo();

            if (casilla.Presente == null)
            {
                continue;
            }

            Unidad unidadObjetivo = casilla.Presente.GetComponent<Unidad>();
            if (unidadObjetivo != null)
            {
                lObjetivosPosibles.Add(unidadObjetivo);
            }
        }

        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = new List<Unidad>(lObjetivosPosibles);
        BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
    }

    private List<object> RecolectarObjetivosFilaActual()
    {
        List<object> objetivos = new List<object>();
        if (scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
        {
            return objetivos;
        }

        foreach (Casilla casilla in scEstaUnidad.CasillaPosicion.ObtenerCasillasRango(6, 0))
        {
            if (casilla.Presente == null)
            {
                continue;
            }

            Unidad unidadObjetivo = casilla.Presente.GetComponent<Unidad>();
            if (unidadObjetivo != null)
            {
                objetivos.Add(unidadObjetivo);
            }
        }

        return objetivos;
    }

    private bool HayEnemigosEnFilaActual()
    {
        if (scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null)
        {
            return false;
        }

        foreach (Casilla casilla in scEstaUnidad.CasillaPosicion.ObtenerCasillasRango(6, 0))
        {
            if (casilla.Presente != null && casilla.Presente.GetComponent<Unidad>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private bool TryResolverMovimiento(out Casilla destinoDuelista, out Casilla destinoAliado, out Unidad aliadoADesplazar, out string motivo)
    {
        destinoDuelista = null;
        destinoAliado = null;
        aliadoADesplazar = null;
        motivo = string.Empty;

        if (scEstaUnidad == null || scEstaUnidad.CasillaPosicion == null || scEstaUnidad.CasillaPosicion.ladoGO == null)
        {
            motivo = "No puede lanzar esta habilidad";
            return false;
        }

        LadoManager ladoPropio = scEstaUnidad.CasillaPosicion.ladoGO.GetComponent<LadoManager>();
        if (ladoPropio == null)
        {
            motivo = "No puede lanzar esta habilidad";
            return false;
        }

        destinoDuelista = ladoPropio.ObtenerCasillaPorIndex(3, scEstaUnidad.CasillaPosicion.posY);
        if (destinoDuelista == null)
        {
            motivo = "No hay casilla frontal disponible";
            return false;
        }

        int origenX = scEstaUnidad.CasillaPosicion.posX;
        if (origenX >= 3)
        {
            destinoDuelista = scEstaUnidad.CasillaPosicion;
            return true;
        }

        for (int posX = origenX + 1; posX <= 3; posX++)
        {
            Casilla casillaPaso = ladoPropio.ObtenerCasillaPorIndex(posX, scEstaUnidad.CasillaPosicion.posY);
            if (casillaPaso == null)
            {
                motivo = "No hay trayecto valido";
                return false;
            }

            if (casillaPaso.Presente == null || casillaPaso.Presente == scEstaUnidad.gameObject)
            {
                continue;
            }

            Obstaculo obstaculo = casillaPaso.Presente.GetComponent<Obstaculo>();
            if (obstaculo != null)
            {
                motivo = "El trayecto esta bloqueado";
                return false;
            }

            Unidad unidadBloqueando = casillaPaso.Presente.GetComponent<Unidad>();
            if (unidadBloqueando == null || unidadBloqueando.CasillaPosicion == null || unidadBloqueando.CasillaPosicion.lado != scEstaUnidad.CasillaPosicion.lado)
            {
                motivo = "El trayecto esta bloqueado";
                return false;
            }

            bool esDestinoFinal = posX == 3;
            if (!esDestinoFinal)
            {
                if (NIVEL < 3)
                {
                    motivo = "El trayecto esta bloqueado";
                    return false;
                }

                continue;
            }

            aliadoADesplazar = unidadBloqueando;
            destinoAliado = ladoPropio.ObtenerCasillaPorIndex(2, scEstaUnidad.CasillaPosicion.posY);
            if (destinoAliado == null)
            {
                motivo = "No hay espacio para intercambiar";
                return false;
            }

            if (destinoAliado.Presente != null && destinoAliado.Presente != scEstaUnidad.gameObject)
            {
                motivo = "No hay espacio para intercambiar";
                return false;
            }
        }

        return true;
    }

    private async Task EsperarMovimientoForzadoAsync(Unidad duelista, Unidad aliado)
    {
        float timeout = Time.time + 2.5f;
        while (Time.time < timeout)
        {
            bool duelistaLista = duelista == null || (duelista.CasillaForzadoaMover == null && !duelista.movimientoEnCurso);
            bool aliadoListo = aliado == null || (aliado.CasillaForzadoaMover == null && !aliado.movimientoEnCurso);
            if (duelistaLista && aliadoListo)
            {
                break;
            }

            await Task.Yield();
        }
    }

    private void CancelarSeleccion()
    {
        if (BattleManager.Instance == null)
        {
            return;
        }

        BattleManager.Instance.bOcupado = false;
        BattleManager.Instance.HabilidadActiva = null;
        BattleManager.Instance.SeleccionandoObjetivo = false;
        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
        BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
        BattleManager.Instance.LimpiarCapasCasillas();
        if (BattleManager.Instance.scUIContadorAP != null)
        {
            BattleManager.Instance.scUIContadorAP.ResetearCirculos();
        }
        BattleManager.Instance.scUIBotonesHab?.DeseleccionarTodas();
    }
}
