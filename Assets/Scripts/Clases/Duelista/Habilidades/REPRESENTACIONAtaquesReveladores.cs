using UnityEngine;

public class REPRESENTACIONAtaquesReveladores : Habilidad
{
    public override void Awake()
    {
        nombre = "Ataques Reveladores";
        IDenClase = 1;
        costoAP = 0;
        costoPM = 0;
        cooldownMax = 0;
        cooldownActual = 0;
        requiereRecurso = 0;
        Usuario = gameObject;
        scEstaUnidad = Usuario.GetComponent<Unidad>();
        esZonal = false;
        enArea = 0;
        esforzable = 0;
        esCargable = false;
        esMelee = false;
        bAfectaObstaculos = false;
        poneTrampas = false;
        poneObstaculo = false;
        esHostil = false;
        esDiscreta = true;

        imHab = Resources.Load<Sprite>("imHab/Duelista_AtaquesReveladores");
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
        string nombreDebuff = TRADU.i != null ? TRADU.i.Traducir("Vulnerabilidad Expuesta") : "Vulnerabilidad Expuesta";

        int bonusCritPorcentaje = 5;
        int bonusDanioCritico = 0;
        int duracion = 2;

        if (NIVEL > 1) { bonusDanioCritico += 10; }
        if (NIVEL > 2) { bonusCritPorcentaje += 5; }
        if (NIVEL == 4) { bonusDanioCritico += 15; }
        if (NIVEL == 5) { duracion += 1; }

        string sufijoNivel = "I";
        if (NIVEL == 2) { sufijoNivel = "II"; }
        else if (NIVEL == 3) { sufijoNivel = "III"; }
        else if (NIVEL == 4) { sufijoNivel = "IV a"; }
        else if (NIVEL == 5) { sufijoNivel = "IV b"; }

        string colorTitulo = "#5dade2";
        string colorEncabezado = "#44d3ec";
        {
            bool esChinoG = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
            string L(string es, string en, string pt, string zh) => esIngles ? en : esChinoG ? zh : esPortugues ? pt : es;
            string vuln = TerminoDescripcion(TerminoDescripcionId.VulnerabilidadExpuesta, L("Vulnerabilidad Expuesta", "Exposed Vulnerability", "Vulnerabilidade Exposta", "弱点暴露"));
            string crit = TerminoDescripcion(TerminoDescripcionId.Critico, L("Crítico", "Crit", "Crítico", "暴击"), "critico");
            string prox = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? L("Próximo nivel: +10% de daño crítico recibido.", "+10% critical damage taken.", "Próximo nível: +10% de dano crítico sofrido.", "受到的暴击伤害 +10%。")
                : NIVEL == 2 ? L("Próximo nivel: +5% de Crítico contra objetivos expuestos.", "+5% Crit against exposed targets.", "Próximo nível: +5% de Crítico contra alvos expostos.", "对已暴露目标的暴击率 +5%。")
                : NIVEL == 3 ? L("Opción A: +15% de daño crítico recibido. Opción B: +1 turno de duración.", "Option A: +15% critical damage taken. Option B: +1 turn duration.", "Opção A: +15% de dano crítico sofrido. Opção B: +1 turno de duração.", "选项A：受到的暴击伤害 +15%。选项B：持续时间 +1 回合。")
                : null;
            string ef = L($"Los ataques contra el objetivo obtienen +{bonusCritPorcentaje}% {crit}", $"Attacks against the target gain +{bonusCritPorcentaje}% {crit}", $"Ataques contra o alvo recebem +{bonusCritPorcentaje}% {crit}", $"对该目标的攻击{crit} +{bonusCritPorcentaje}%");
            if (bonusDanioCritico > 0) { ef += L($"; los impactos críticos infligen +{bonusDanioCritico}% de daño", $"; critical hits deal +{bonusDanioCritico}% damage", $"; acertos críticos causam +{bonusDanioCritico}% de dano", $"；暴击造成的伤害 +{bonusDanioCritico}%"); }
            ef += L(".", ".", ".", "。");
            txtDescripcion = ConstruirDescripcionGrilla(
                L("Ataques Reveladores ", "Revealing Attacks ", "Ataques Reveladores ", "破绽攻击 ") + sufijoNivel,
                L("Pasiva: infligir daño a los enemigos los expone a ataques críticos posteriores.", "Passive: Damaging enemies exposes them to critical follow-up attacks.", "Passiva: causar dano aos inimigos os expõe a ataques críticos posteriores.", "被动：对敌人造成伤害会使其暴露于后续的暴击之下。"),
                new System.Collections.Generic.List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Activacion, L("Inflige daño a un enemigo.", "Deals damage to an enemy.", "Causa dano a um inimigo.", "对一名敌人造成伤害。")),
                    FilaGrilla(EtiquetaGrilla.Efecto, L($"Aplica {vuln} ({duracion} turnos; acumulable).", $"Applies {vuln} ({duracion} turns; stackable).", $"Aplica {vuln} ({duracion} turnos; acumulável).", $"施加{vuln}（持续 {duracion} 回合；可叠加）。")),
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.VulnerabilidadExpuesta, L("Expuesto", "Exposed", "Exposto", "暴露")), ef)
                },
                proximaMejora: prox);
            return;
        }

        string cuerpo = "";
        if (esIngles)
        {
            cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Passive\n";
            cuerpo += $"<color={colorEncabezado}><b>Trigger:</b></color> when the Duelist deals damage\n";
            cuerpo += $"<color={colorEncabezado}><b>Effect:</b></color> applies {nombreDebuff} for {duracion} turns\n";
            cuerpo += $"<color={colorEncabezado}><b>{nombreDebuff}:</b></color> attacks against that target gain +{bonusCritPorcentaje}% Crit";
            if (bonusDanioCritico > 0) { cuerpo += $", critical hits deal +{bonusDanioCritico}% damage"; }
        }
        else if (esPortugues)
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Passiva\n";
            cuerpo += $"<color={colorEncabezado}><b>Gatilho:</b></color> ao causar dano\n";
            cuerpo += $"<color={colorEncabezado}><b>Efeito:</b></color> aplica {nombreDebuff} por {duracion} turnos\n";
            cuerpo += $"<color={colorEncabezado}><b>{nombreDebuff}:</b></color> ataques contra esse alvo ganham +{bonusCritPorcentaje}% Critico";
            if (bonusDanioCritico > 0) { cuerpo += $", criticos causam +{bonusDanioCritico}% de dano"; }
        }
        else
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Pasiva\n";
            cuerpo += $"<color={colorEncabezado}><b>Disparo:</b></color> al causar daño\n";
            cuerpo += $"<color={colorEncabezado}><b>Efecto:</b></color> aplica {nombreDebuff} por {duracion} turnos\n";
            cuerpo += $"<color={colorEncabezado}><b>{nombreDebuff}:</b></color> ataques contra ese objetivo ganan +{bonusCritPorcentaje}% Crítico";
            if (bonusDanioCritico > 0) { cuerpo += $", críticos causan +{bonusDanioCritico}% de daño"; }
        }

        string titulo = esIngles ? "Revealing Attacks " + sufijoNivel : esPortugues ? "Ataques Reveladores " + sufijoNivel : "Ataques Reveladores " + sufijoNivel;
        string subtitulo = esIngles
            ? "Damaging hits expose the target to critical follow-up."
            : esPortugues
                ? "Golpes com dano expoem o alvo a criticos posteriores."
                : "Los golpes con daño exponen al objetivo a críticos posteriores.";

        txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size>\n\n";
        txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
        txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
        txtDescripcion += cuerpo;

        bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
        if (!mostrarProximoNivel) { return; }

        if (esIngles)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +10% critical damage taken.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: +5% Crit against exposed targets.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+15% critical damage taken) or Option B (+1 duration).</color>"; }
        }
        else if (esPortugues)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: +10% de dano critico recebido.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +5% Crítico contra alvos expostos.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+15% de dano critico recebido) ou Opcao B (+1 duracao).</color>"; }
        }
        else
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +10% daño crítico recibido.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: +5% Crítico contra objetivos expuestos.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+15% daño crítico recibido) u Opción B (+1 duración).</color>"; }
        }
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada) { }

    public override void Activar() { }
}
