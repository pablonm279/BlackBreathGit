using UnityEngine;

public class REPRESENTACIONEvasionMaestra : Habilidad
{
    public bool ActivaEnCombate { get; private set; } = true;

    public bool AlternarEnCombate()
    {
        ActivaEnCombate = !ActivaEnCombate;
        ActualizarDescripcion();
        return ActivaEnCombate;
    }

    public void ReiniciarEstadoCombate()
    {
        ActivaEnCombate = true;
        ActualizarDescripcion();
    }

    public override void Awake()
    {
        nombre = "Evasion Maestra";
        IDenClase = 2;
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

        imHab = Resources.Load<Sprite>("imHab/Duelista_EvasionMaestra");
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

        int usosPorTurno = NIVEL == 4 ? 2 : 1;
        bool daImpulso = NIVEL > 1;
        bool daEvasion = NIVEL > 2;
        bool aplicaTambaleando = NIVEL == 5;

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
            string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, L("AP", "AP", "AP", "行动点"), "ap");
            string ap2 = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, L("AP", "AP", "AP", "行动点"));
            string impulso = TerminoDescripcion(TerminoDescripcionId.Impulso, L("Impulso", "Impulse", "Impulso", "冲劲"));
            string evasion = TerminoDescripcion(TerminoDescripcionId.Evasion, L("Evasión", "Evasion", "Evasão", "闪避"), "Estado_evasion");
            string reflejos = TerminoDescripcion(TerminoDescripcionId.SalvacionReflejos, L("Reflejos", "Reflex", "Reflexos", "反射"), "ic_Reflejos");
            string tamb = TerminoDescripcion(TerminoDescripcionId.Tambaleando, L("Tambaleante", "Staggering", "Cambaleante", "踉跄"));
            string def = TerminoDescripcion(TerminoDescripcionId.Defensa, L("Defensa", "Defense", "Defesa", "防御"), "IconoDefensa");
            string prox = !DebeMostrarProximaMejoraDescripcion() ? null
                : NIVEL < 2 ? L("Próximo nivel: +1 Impulso al activarse.", "+1 Impulse on trigger.", "Próximo nível: +1 Impulso ao ativar.", "触发时额外获得 +1 冲劲。")
                : NIVEL == 2 ? L("Próximo nivel: +1 Evasión al activarse.", "+1 Evasion on trigger.", "Próximo nível: +1 Evasão ao ativar.", "触发时额外获得 +1 闪避。")
                : NIVEL == 3 ? L("Opción A: +1 uso por turno. Opción B: salvación de Reflejos para Tambaleante.", "Option A: +1 use per turn. Option B: Reflex save for Staggering.", "Opção A: +1 uso por turno. Opção B: salvaguarda de Reflexos para Cambaleante.", "选项A：每回合次数 +1。选项B：可用反射豁免抵抗踉跄。")
                : null;
            string estado = ActivaEnCombate ? L("Activa", "Enabled", "Ativa", "启用") : L("Desactivada", "Disabled", "Desativada", "禁用");
            string plural = usosPorTurno == 1 ? string.Empty : "s";
            var filas = new System.Collections.Generic.List<LineaDescripcionNormalizada>
            {
                LineaDescripcion(L("Control", "Control", "Controle", "控制"), L($"Alternancia gratuita en combate. Estado actual: {estado}.", $"Free combat toggle. Current state: {estado}.", $"Alternância gratuita em combate. Estado atual: {estado}.", $"免费的战斗内切换开关。当前状态：{estado}。")),
                FilaGrilla(EtiquetaGrilla.Activacion, L("Esquiva un ataque cuerpo a cuerpo.", "Dodges a melee attack.", "Desvia de um ataque corpo a corpo.", "闪避一次近战攻击。")),
                FilaGrilla(EtiquetaGrilla.Efecto, L($"Retrocede 1 casilla y el atacante pierde todo el {ap} restante.", $"Steps 1 tile backward and the attacker loses all remaining {ap}.", $"Recua 1 casa e o atacante perde todo o {ap} restante.", $"后退 1 格，且攻击者失去其剩余的全部{ap}。")),
                LineaDescripcion(L("Movimiento", "Movement", "Movimento", "移动"), L("Si está ocupada, intenta las diagonales traseras; nunca entra en casillas con trampas.", "If occupied, tries the rear diagonals; never enters trapped tiles.", "Se estiver ocupada, tenta as diagonais traseiras; nunca entra em casas com armadilhas.", "若该格已被占用，则尝试后方对角格；绝不会进入布有陷阱的格子。")),
                FilaGrilla(EtiquetaGrilla.Limite, L($"{usosPorTurno} uso{plural} por turno.", $"{usosPorTurno} use{plural} per turn.", $"{usosPorTurno} uso{plural} por turno.", $"每回合 {usosPorTurno} 次。"))
            };
            string punto = esChinoG ? "。" : ".";
            if (daImpulso) { filas.Add(FilaGrilla(EtiquetaGrilla.Bonificacion, $"+1 {impulso}{punto}")); }
            if (daEvasion) { filas.Add(FilaGrilla(EtiquetaGrilla.Bonificacion, $"+1 {evasion}{punto}")); }
            if (aplicaTambaleando)
            {
                filas.Add(FilaGrilla(EtiquetaGrilla.Salvacion, L($"{reflejos} del atacante vs CD 10.", $"Attacker's {reflejos} vs DC 10.", $"{reflejos} do atacante vs CD 10.", $"攻击者进行{reflejos}豁免，对抗难度 10。")));
                filas.Add(FilaGrilla(EtiquetaGrilla.SalvacionFallida, L($"Obtiene {tamb}: -1 {ap2} máximo, -2 {def} (1 turno).", $"Gains {tamb}: -1 max {ap2}, -2 {def} (1 turn).", $"Recebe {tamb}: -1 {ap2} máximo, -2 {def} (1 turno).", $"获得{tamb}：最大{ap2} -1，{def} -2（持续 1 回合）。")));
            }
            txtDescripcion = ConstruirDescripcionGrilla(
                L("Evasión Maestra ", "Master Evasion ", "Evasão Mestra ", "精妙闪避 ") + sufijoNivel,
                L("Pasiva: esquivar un ataque cuerpo a cuerpo interrumpe al atacante y crea distancia.", "Passive: Dodging a melee attack interrupts the attacker and creates distance.", "Passiva: desviar de um ataque corpo a corpo interrompe o atacante e cria distância.", "被动：闪避一次近战攻击会打断攻击者并拉开距离。"),
                filas,
                proximaMejora: prox);
            return;
        }

        string cuerpo = "";
        if (esIngles)
        {
            cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Passive\n";
            cuerpo += $"<color={colorEncabezado}><b>Trigger:</b></color> when the Duelist dodges a melee attack\n";
            cuerpo += $"<color={colorEncabezado}><b>Movement:</b></color> steps 1 tile backward; if occupied, tries back diagonals\n";
            cuerpo += $"<color={colorEncabezado}><b>Restriction:</b></color> never moves into trapped tiles\n";
            cuerpo += $"<color={colorEncabezado}><b>Interrupt:</b></color> attacker loses all remaining AP\n";
            cuerpo += $"<color={colorEncabezado}><b>Uses per turn:</b></color> {usosPorTurno}";
            if (daImpulso) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Self:</b></color> +1 Impulse"; }
            if (daEvasion) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Self:</b></color> +1 Evasion"; }
            if (aplicaTambaleando) { cuerpo += "\n" + $"<color={colorEncabezado}><b>On trigger:</b></color> attacker rolls Reflex Save vs DC 10; on fail gains Staggering (-1 max AP, -2 Defense, 1 turn)"; }
        }
        else if (esPortugues)
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Passiva\n";
            cuerpo += $"<color={colorEncabezado}><b>Gatilho:</b></color> quando esquiva de um ataque melee\n";
            cuerpo += $"<color={colorEncabezado}><b>Movimento:</b></color> recua 1 casa; se ocupada, tenta diagonais para tras\n";
            cuerpo += $"<color={colorEncabezado}><b>Restricao:</b></color> nunca move para casas com armadilhas\n";
            cuerpo += $"<color={colorEncabezado}><b>Interrupcao:</b></color> atacante perde todo AP restante\n";
            cuerpo += $"<color={colorEncabezado}><b>Usos por turno:</b></color> {usosPorTurno}";
            if (daImpulso) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Proprio:</b></color> +1 Impulso"; }
            if (daEvasion) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Proprio:</b></color> +1 Evasao"; }
            if (aplicaTambaleando) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Ao ativar:</b></color> atacante rola Reflexos vs CD 10; se falhar ganha Cambaleando (-1 AP max, -2 Defesa, 1 turno)"; }
        }
        else
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Pasiva\n";
            cuerpo += $"<color={colorEncabezado}><b>Disparo:</b></color> cuando esquiva un ataque melee\n";
            cuerpo += $"<color={colorEncabezado}><b>Movimiento:</b></color> retrocede 1 casilla; si esta ocupada, intenta diagonales atras\n";
            cuerpo += $"<color={colorEncabezado}><b>Restriccion:</b></color> nunca se mueve a casillas con trampas\n";
            cuerpo += $"<color={colorEncabezado}><b>Interrupcion:</b></color> atacante pierde todo su AP restante\n";
            cuerpo += $"<color={colorEncabezado}><b>Usos por turno:</b></color> {usosPorTurno}";
            if (daImpulso) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Propio:</b></color> +1 Impulso"; }
            if (daEvasion) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Propio:</b></color> +1 Evasion"; }
            if (aplicaTambaleando) { cuerpo += "\n" + $"<color={colorEncabezado}><b>Al activarse:</b></color> atacante tira TS Reflejos vs DC 10; si falla gana Tambaleando (-1 AP max, -2 Defensa, 1 turno)"; }
        }

        string titulo = esIngles ? "Master Evasion " + sufijoNivel : esPortugues ? "Evasao Mestra " + sufijoNivel : "Evasion Maestra " + sufijoNivel;
        string subtitulo = esIngles
            ? "Dodge melee attacks, step back and interrupt the attacker."
            : esPortugues
                ? "Esquiva ataques melee, recua e interrompe o atacante."
                : "Esquiva ataques melee, retrocede e corta el turno del atacante.";

        txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size>\n\n";
        txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
        txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
        txtDescripcion += cuerpo;

        bool mostrarProximoNivel = CampaignManager.Instance != null && CampaignManager.Instance.scMenuPersonajes != null && CampaignManager.Instance.scMenuPersonajes.pSel != null && CampaignManager.Instance.scMenuPersonajes.pSel.NivelPuntoHabilidad > 0;
        if (!mostrarProximoNivel) { return; }

        if (esIngles)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: gains +1 Impulse on trigger.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: gains +1 Evasion on trigger.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Next Level: Option A (+1 use per turn) or Option B (Reflex save for Staggering).</color>"; }
        }
        else if (esPortugues)
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: ganha +1 Impulso ao ativar.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: ganha +1 Evasao ao ativar.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Proximo Nivel: Opcao A (+1 uso por turno) ou Opcao B (Reflexos para Cambaleando).</color>"; }
        }
        else
        {
            if (NIVEL < 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: gana +1 Impulso al activarse.</color>"; }
            else if (NIVEL == 2) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: gana +1 Evasion al activarse.</color>"; }
            else if (NIVEL == 3) { txtDescripcion += "\n\n<color=#dfea02>- Próximo Nivel: Opción A (+1 uso por turno) u Opción B (TS Reflejos para Tambaleando).</color>"; }
        }
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada) { }

    public override void Activar() { }
}
