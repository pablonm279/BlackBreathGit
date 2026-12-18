using System.Collections.Generic;
using UnityEngine;

public class RecuperarAire : Habilidad
{
    [SerializeField] private GameObject VFXenObjetivo;

    private const string BuffNombre = "Recuperando Aire";
    private const string MotivoPosicion = "Solo en columna trasera.";
    private readonly List<Unidad> objetivosPosibles = new List<Unidad>();

    public override void Awake()
    {
        nombre = "Recuperar Aire";
        IDenClase = 8;
        costoAP = 2;
        costoPM = 0;
        Usuario = gameObject;
        scEstaUnidad = Usuario.GetComponent<Unidad>();
        esZonal = false;
        enArea = 0;
        esforzable = 0;
        esCargable = false;
        esMelee = false;
        esHostil = false;
        cooldownMax = 5;
        bAfectaObstaculos = false;

        imHab = Resources.Load<Sprite>("imHab/Duelista_RecuperarAire");
        if (imHab == null)
        {
            imHab = Resources.Load<Sprite>("imHab/Duelista_habilidad");
        }

        ActualizarDescripcion();
    }

    public override void ActualizarDescripcion()
    {
        bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
        bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;

        int apMax = 3;
        int dadosCuracion = ObtenerDadosCuracion();
        string rangoCuracion = FormatearRangoDados(dadosCuracion, 10);
        int defensa = ObtenerModDefensa();
        int impulso = ObtenerCantidadImpulso();
        int valentia = ObtenerCantidadValentia();

        string tituloEs = "Recuperar Aire I";
        string tituloEn = "Catch Breath I";
        string tituloPt = "Recuperar Folego I";
        if (NIVEL == 2) { tituloEs = "Recuperar Aire II"; tituloEn = "Catch Breath II"; tituloPt = "Recuperar Folego II"; }
        if (NIVEL == 3) { tituloEs = "Recuperar Aire III"; tituloEn = "Catch Breath III"; tituloPt = "Recuperar Folego III"; }
        if (NIVEL == 4) { tituloEs = "Recuperar Aire IV a"; tituloEn = "Catch Breath IV a"; tituloPt = "Recuperar Folego IV a"; }
        if (NIVEL == 5) { tituloEs = "Recuperar Aire IV b"; tituloEn = "Catch Breath IV b"; tituloPt = "Recuperar Folego IV b"; }

        string colorTitulo = "#5dade2";
        string colorEncabezado = "#44d3ec";
        string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
        string iconoCooldown = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"cooldown\"></voffset></size><space=-0.35em>";
        string costoSuperior = $"{costoAP} {iconoAP}  {cooldownMax} {iconoCooldown}";

        string curaRangoT = TerminoDescripcion(TerminoDescripcionId.Curacion, rangoCuracion);
        string impT = TerminoDescripcion(TerminoDescripcionId.Impulso, $"+{impulso}");
        string valT = TerminoDescripcion(TerminoDescripcionId.Valentia, $"+{valentia}", "Valentía");
        string apMaxT = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, $"+{apMax}");
        string defModT = TerminoDescripcion(TerminoDescripcionId.Defensa, defensa > 0 ? $"+{defensa}" : defensa.ToString());

        if (esIngles)
        {
            string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");
            string defensaTermino = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
            string curacion = TerminoDescripcion(TerminoDescripcionId.Curacion, "healing");
            string impulsoTermino = TerminoDescripcion(TerminoDescripcionId.Impulso, "Impulse");
            string valentiaTermino = TerminoDescripcion(TerminoDescripcionId.Valentia, "Valour", "Valentía");
            string proximaMejora = null;
            if (DebeMostrarProximaMejoraDescripcion())
            {
                if (NIVEL < 2) proximaMejora = "+1 Defense.";
                else if (NIVEL == 2) proximaMejora = "+1-10 healing.";
                else if (NIVEL == 3) proximaMejora = "Option A: +1 Impulse. Option B: +1 Valour.";
            }

            txtDescripcion = ConstruirDescripcionGrilla(
                tituloEn,
                "Recovers in the rear column and prepares for the next turn.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Objetivo, "Self"),
                    FilaGrilla(EtiquetaGrilla.Requisito, "Rear column"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Efecto, $"Restores {curaRangoT} HP as {curacion} and gains {impT} {impulsoTermino} and {valT} {valentiaTermino}"),
                    FilaGrilla(EtiquetaGrilla.Bonificacion, $"{apMaxT} max {ap} (2 turns), {defModT} {defensaTermino} until next turn"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Uso, "Ends the turn")
                },
                proximaMejora: proximaMejora);
            return;
        }
        if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
        {
            string tituloZh = "喘息 I";
            if (NIVEL == 2) { tituloZh = "喘息 II"; }
            if (NIVEL == 3) { tituloZh = "喘息 III"; }
            if (NIVEL == 4) { tituloZh = "喘息 IV a"; }
            if (NIVEL == 5) { tituloZh = "喘息 IV b"; }

            string apZh = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "行动点", "ap");
            string defZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
            string curaZh = TerminoDescripcion(TerminoDescripcionId.Curacion, "治疗");
            string impZh = TerminoDescripcion(TerminoDescripcionId.Impulso, "冲劲");
            string valZh = TerminoDescripcion(TerminoDescripcionId.Valentia, "勇气", "Valentía");
            string proxZh = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? "防御 +1。"
                : NIVEL == 2 ? "治疗量 +1-10。"
                : NIVEL == 3 ? "选项A：冲劲 +1。选项B：勇气 +1。"
                : null;
            txtDescripcion = ConstruirDescripcionGrilla(
                tituloZh,
                "在后排恢复状态，为下一回合做准备。",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Objetivo, "自身"),
                    FilaGrilla(EtiquetaGrilla.Requisito, "必须处于后排"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Efecto, $"作为{curaZh}恢复 {curaRangoT} 点生命值；获得 {impT} {impZh} 和 {valT} {valZh}"),
                    FilaGrilla(EtiquetaGrilla.Bonificacion, $"最大{apZh} {apMaxT}（持续 2 回合），{defModT} {defZh}（直到下一回合）"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Uso, "结束本回合")
                },
                proximaMejora: proxZh);
            return;
        }
        if (esPortugues)
        {
            string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");
            string def = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
            string cura = TerminoDescripcion(TerminoDescripcionId.Curacion, "cura");
            string imp = TerminoDescripcion(TerminoDescripcionId.Impulso, "Impulso");
            string val = TerminoDescripcion(TerminoDescripcionId.Valentia, "Valentia", "Valentía");
            string prox = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? "Próximo nível: +1 Defesa."
                : NIVEL == 2 ? "Próximo nível: +1-10 de cura."
                : NIVEL == 3 ? "Opção A: +1 Impulso. Opção B: +1 Valentia."
                : null;
            txtDescripcion = ConstruirDescripcionGrilla(
                tituloPt,
                "Recupera-se na coluna traseira e se prepara para o próximo turno.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Objetivo, "A própria Duelista"),
                    FilaGrilla(EtiquetaGrilla.Requisito, "Coluna traseira"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Efecto, $"Restaura {curaRangoT} HP como {cura} e recebe {impT} {imp} e {valT} {val}"),
                    FilaGrilla(EtiquetaGrilla.Bonificacion, $"{apMaxT} {ap} máximo (2 turnos), {defModT} {def} até o próximo turno"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Uso, "Encerra o turno")
                },
                proximaMejora: prox);
            return;
        }
        {
            string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP", "ap");
            string def = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa");
            string cura = TerminoDescripcion(TerminoDescripcionId.Curacion, "curación");
            string imp = TerminoDescripcion(TerminoDescripcionId.Impulso, "Impulso");
            string val = TerminoDescripcion(TerminoDescripcionId.Valentia, "Valentía", "Valentía");
            string prox = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? "Próximo nivel: +1 Defensa."
                : NIVEL == 2 ? "Próximo nivel: +1-10 de curación."
                : NIVEL == 3 ? "Opción A: +1 Impulso. Opción B: +1 Valentía."
                : null;
            txtDescripcion = ConstruirDescripcionGrilla(
                tituloEs,
                "Se recupera en la columna trasera y se prepara para el siguiente turno.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Objetivo, "La propia Duelista"),
                    FilaGrilla(EtiquetaGrilla.Requisito, "Columna trasera"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Efecto, $"Restaura {curaRangoT} HP como {cura} y obtiene {impT} {imp} y {valT} {val}"),
                    FilaGrilla(EtiquetaGrilla.Bonificacion, $"{apMaxT} {ap} máximo (2 turnos), {defModT} {def} hasta el próximo turno"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.Uso, "Termina el turno")
                },
                proximaMejora: prox);
            return;
        }

        string cuerpo = "";
        if (esIngles)
        {
            cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Self recovery\n";
            cuerpo += $"<color={colorEncabezado}><b>Position:</b></color> rear column only\n";
            cuerpo += $"<color={colorEncabezado}><b>Effect:</b></color> +{apMax} Max AP (2 turns), {defensa} Defense until next turn\n";
            cuerpo += $"<color={colorEncabezado}><b>Immediate:</b></color> heals {rangoCuracion}, +{impulso} Impulse, +{valentia} Valour\n";
            cuerpo += $"<color={colorEncabezado}><b>Turn flow:</b></color> ends turn";
        }
        else if (esPortugues)
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Recuperacao propria\n";
            cuerpo += $"<color={colorEncabezado}><b>Posicao:</b></color> apenas na coluna traseira\n";
            cuerpo += $"<color={colorEncabezado}><b>Efeito:</b></color> +{apMax} AP max (2 turnos), {defensa} Defesa ate o proximo turno\n";
            cuerpo += $"<color={colorEncabezado}><b>Imediato:</b></color> cura {rangoCuracion}, +{impulso} Impulso, +{valentia} Valentía\n";
            cuerpo += $"<color={colorEncabezado}><b>Fluxo de turno:</b></color> termina turno";
        }
        else
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Recuperacion propia\n";
            cuerpo += $"<color={colorEncabezado}><b>Posicion:</b></color> solo en columna trasera\n";
            cuerpo += $"<color={colorEncabezado}><b>Efecto:</b></color> +{apMax} AP max (2 turnos), {defensa} Defensa hasta el próximo turno\n";
            cuerpo += $"<color={colorEncabezado}><b>Inmediato:</b></color> cura {rangoCuracion}, +{impulso} Impulso, +{valentia} Valentía\n";
            cuerpo += $"<color={colorEncabezado}><b>Flujo de turno:</b></color> termina turno";
        }

        string titulo = esIngles ? tituloEn : esPortugues ? tituloPt : tituloEs;
        string subtitulo = esIngles
            ? "Take a breather in the rear column and prepare for the next turn."
            : esPortugues
                ? "Faça uma pausa na coluna traseira e se prepare para a próxima rodada."
                : "Se toma un descanso en la columna trasera y se prepara para el combate.";

        txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n";
        txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
        txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
        txtDescripcion += cuerpo;

        bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
        if (!mostrarProximoNivel) { return; }

        if (esIngles)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1 Defense.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +1-10 healing.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1 Impulse) or Option B (+1 Valour).</color>"; }
        }
        else if (esPortugues)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +1 Defesa.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1-10 cura.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1 Impulso) ou Opcao B (+1 Valentia).</color>"; }
        }
        else
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1 Defensa.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +1-10 curación.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1 Impulso) u Opción B (+1 Valentía).</color>"; }
        }
    }

    public override void Activar()
    {
        if (!PuedeActivarseDesdePosicionActual(out string motivo))
        {
            scEstaUnidad?.GenerarTextoFlotante(TRADU.i.Traducir(motivo), Color.gray, FloatingTextContext.Generic);
            return;
        }

        ObtenerObjetivos();
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
    {
        if (obj is not Unidad objetivo)
        {
            return;
        }

        objetivo.RemoverBuffNombre(BuffNombre);

        Buff buff = new Buff();
        buff.buffNombre = BuffNombre;
        buff.buffDescr = string.Empty; // las filas ya muestran PA Máximo +3 y la Defensa
        buff.boolfDebufftBuff = true;
        buff.esStackeable = false;
        buff.DuracionBuffRondas = 2;
        buff.cantAPMax = 3;
        buff.cantDefensa = ObtenerModDefensa();
        buff.AplicarBuff(objetivo);
        ComponentCopier.CopyComponent(buff, objetivo.gameObject);

        objetivo.RecibirCuracion(TiradaDeDados.TirarDados(ObtenerDadosCuracion(), 10), false);
        Estados.Aplicar_MovimientoAbaratado(objetivo, ObtenerCantidadImpulso(), scEstaUnidad);
        objetivo.SumarValentia(ObtenerCantidadValentia());

        objetivo.Marcar(0);
        BattleManager.Instance.TerminarTurno();

        
                VFXAplicar(objetivo.gameObject);
                DuelistaVfx.RecuperarAire(objetivo);
    }

     void VFXAplicar(GameObject objetivo)
    {
        VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_RecuperarAire");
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
    public bool PuedeActivarseDesdePosicionActual(out string motivo)
    {
        motivo = MotivoPosicion;
        return scEstaUnidad != null && scEstaUnidad.CasillaPosicion != null && scEstaUnidad.CasillaPosicion.posX == 1;
    }

    private void ObtenerObjetivos()
    {
        objetivosPosibles.Clear();
        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();

        if (scEstaUnidad == null)
        {
            return;
        }

        objetivosPosibles.Add(scEstaUnidad);
        if (scEstaUnidad.CasillaPosicion != null)
        {
            scEstaUnidad.CasillaPosicion.ActivarCapaColorAzul();
        }
        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Add(scEstaUnidad);
    }

    private int ObtenerDadosCuracion()
    {
        return NIVEL > 2 ? 4 : 3;
    }

    private int ObtenerModDefensa()
    {
        return NIVEL > 1 ? -3 : -4;
    }

    private int ObtenerCantidadImpulso()
    {
        return NIVEL == 4 ? 3 : 2;
    }

    private int ObtenerCantidadValentia()
    {
        return NIVEL == 5 ? 2 : 1;
    }
}
