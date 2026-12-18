using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Threading.Tasks;
using System;

public class AcumularEnergia : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
      
     public override void  Awake()
    {
      nombre = "Acumular Energía";
      IDenClase = 0; // Intrínseca
      costoAP = 3;
      costoPM = 0;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = false;
      enArea = 0;
      esforzable = 0;
      esCargable = false;
      esMelee = false;
      esHostil = false;
      cooldownMax = 0;
      bAfectaObstaculos = false;

      imHab = Resources.Load<Sprite>("imHab/Canalizador_AcumularEnergia");

       
      ActualizarDescripcion();
    
    }

        public override void ActualizarDescripcion()
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
      var statsUI = ObtenerStatsDescripcionUI();
      int poderActual = statsUI.Poder;
      ClaseCanalizador canalizador = scEstaUnidad as ClaseCanalizador;
      int nivelAcumulacionProtegida = canalizador != null ? canalizador.PASIVA_AcumulacionProtegida : 0;
      int energiaActual = canalizador != null ? canalizador.ObtenerEnergia() : 0;
      int barreraProtegida = 1 + poderActual + 3 * energiaActual;
      if (nivelAcumulacionProtegida > 1) { barreraProtegida += 2; }
      if (nivelAcumulacionProtegida == 4) { barreraProtegida += 4; }
      int tsMentalProtegida = nivelAcumulacionProtegida > 2 ? 2 : 1;
      if (esIngles)
      {
        string energia = TerminoDescripcion(TerminoDescripcionId.Energia, "Energy tier", "Estado_acumularenergia");
        string energiaSinIcono = TerminoDescripcion(TerminoDescripcionId.Energia, "Energy tier");
        string acumulando = TerminoDescripcion(TerminoDescripcionId.Acumulando, "Gathering");
        string salvacionMental = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "Mental save", "ic_mental");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
        string apMax = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "Max AP", "ap");
        string apMaxSinIcono = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "Max AP");
        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Target", "Self"),
          LineaDescripcion("Effect", $"Starts {acumulando} until the start of the next turn."),
          LineaDescripcion("When damaged", $"Makes a {salvacionMental} vs DC 10 + 33% of damage taken.", 1),
          LineaDescripcion("Failed save", $"Stops {acumulando}.", 1),
          LineaDescripcion("If maintained", $"Gains +1 {energia} at the start of the next turn.", 1),
          LineaDescripcion("Energy 1", $"+10% Damage, +5% {critico}."),
          LineaDescripcion("Energy 2", $"+25% Damage, +5% {TerminoDescripcion(TerminoDescripcionId.Critico, "Crit")}, +1 {apMax}."),
          LineaDescripcion("Energy 3", $"+40% Damage, +10% {TerminoDescripcion(TerminoDescripcionId.Critico, "Crit")}, +2 {apMaxSinIcono}.")
        };

        if (nivelAcumulacionProtegida > 0)
        {
          int barreraExtra = nivelAcumulacionProtegida == 4 ? 6 : nivelAcumulacionProtegida > 1 ? 2 : 0;
          string formulaBarrera = $"1 + Power ({poderActual}) + 3 x current {energiaSinIcono}";
          if (barreraExtra > 0) { formulaBarrera += $" + {barreraExtra}"; }
          string barrera = TerminoDescripcion(TerminoDescripcionId.Barrera, "Barrier", "Estado_barrera");
          lineas.Add(LineaDescripcion("Protected Gathering", $"Gains {formulaBarrera} {barrera} and +{tsMentalProtegida} to {TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "Mental saves")} until the next turn."));
          if (nivelAcumulacionProtegida == 5)
          {
            lineas.Add(LineaDescripcion("While Gathering", $"+1 {apMaxSinIcono}.", 1));
          }
        }

        lineas.Add(LineaDescripcion("Use", "Ends the turn."));
        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          "Gather Energy",
          "Concentrates until the next turn to increase Energy by 1.",
          lineas);
        return;
      }
      if (esChino)
      {
        string energiaZh = TerminoDescripcion(TerminoDescripcionId.Energia, "能量等级", "Estado_acumularenergia");
        string energiaSinIconoZh = TerminoDescripcion(TerminoDescripcionId.Energia, "能量等级");
        string acumulandoZh = TerminoDescripcion(TerminoDescripcionId.Acumulando, "积蓄中");
        string salvacionMentalZh = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "心智豁免", "ic_mental");
        string criticoZh = TerminoDescripcion(TerminoDescripcionId.Critico, "暴击", "critico");
        string apMaxZh = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "最大行动点", "ap");
        string apMaxSinIconoZh = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "最大行动点");
        var lineasZh = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("目标", "自身"),
          LineaDescripcion("效果", $"进入{acumulandoZh}状态，持续到下一回合开始。"),
          LineaDescripcion("受到伤害时", $"进行一次 {salvacionMentalZh}，对抗难度 10 + 所受伤害的 33%。", 1),
          LineaDescripcion("豁免失败", $"中断{acumulandoZh}。", 1),
          LineaDescripcion("若保持成功", $"在下一回合开始时获得 +1 {energiaZh}。", 1),
          LineaDescripcion("能量 1", $"伤害 +10%，{criticoZh} +5%。"),
          LineaDescripcion("能量 2", $"伤害 +25%，{TerminoDescripcion(TerminoDescripcionId.Critico, "暴击")} +5%，{apMaxZh} +1。"),
          LineaDescripcion("能量 3", $"伤害 +40%，{TerminoDescripcion(TerminoDescripcionId.Critico, "暴击")} +10%，{apMaxSinIconoZh} +2。")
        };

        if (nivelAcumulacionProtegida > 0)
        {
          int barreraExtraZh = nivelAcumulacionProtegida == 4 ? 6 : nivelAcumulacionProtegida > 1 ? 2 : 0;
          string formulaBarreraZh = $"1 + 威力（{poderActual}）+ 3 × 当前{energiaSinIconoZh}";
          if (barreraExtraZh > 0) { formulaBarreraZh += $" + {barreraExtraZh}"; }
          string barreraZh = TerminoDescripcion(TerminoDescripcionId.Barrera, "屏障", "Estado_barrera");
          lineasZh.Add(LineaDescripcion("受保护的积蓄", $"获得 {formulaBarreraZh} 点{barreraZh}，且{TerminoDescripcion(TerminoDescripcionId.SalvacionMental, "心智豁免")} +{tsMentalProtegida}，持续到下一回合。"));
          if (nivelAcumulacionProtegida == 5)
          {
            lineasZh.Add(LineaDescripcion("积蓄期间", $"{apMaxSinIconoZh} +1。", 1));
          }
        }

        lineasZh.Add(LineaDescripcion("使用", "结束本回合。"));
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          "积蓄能量",
          "专注凝聚直到下一回合，以提升1级能量。",
          lineasZh);
        return;
      }
      {
        bool pt = esPortugues;
        string energia = TerminoDescripcion(TerminoDescripcionId.Energia, pt ? "nível de Energia" : "nivel de Energía", "Estado_acumularenergia");
        string energiaSinIcono = TerminoDescripcion(TerminoDescripcionId.Energia, pt ? "nível de Energia" : "nivel de Energía");
        string acumulando = TerminoDescripcion(TerminoDescripcionId.Acumulando, pt ? "Acumulando" : "Acumulando");
        string salvacionMental = TerminoDescripcion(TerminoDescripcionId.SalvacionMental, pt ? "resistência Mental" : "salvación Mental", "ic_mental");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        string apMax = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP Máx.", "ap");
        string apMaxSinIcono = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, "AP Máx.");
        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion(pt ? "Alvo" : "Objetivo", pt ? "Próprio" : "Propio"),
          LineaDescripcion(pt ? "Efeito" : "Efecto", $"{(pt ? "Começa a" : "Comienza a")} {acumulando} {(pt ? "até o início do próximo turno" : "hasta el inicio del próximo turno")}."),
          LineaDescripcion(pt ? "Ao sofrer dano" : "Al recibir daño", $"{(pt ? "Faz uma" : "Hace una")} {salvacionMental} vs CD 10 + 33% {(pt ? "do dano sofrido" : "del daño recibido")}.", 1),
          LineaDescripcion(pt ? "Falha" : "Fallo", $"{(pt ? "Para de" : "Deja de")} {acumulando}.", 1),
          LineaDescripcion(pt ? "Se mantido" : "Si se mantiene", $"{(pt ? "Recebe" : "Obtiene")} +1 {energia} {(pt ? "no início do próximo turno" : "al inicio del próximo turno")}.", 1),
          LineaDescripcion("Energia 1", $"+10% {(pt ? "Dano" : "Daño")}, +5% {critico}."),
          LineaDescripcion("Energia 2", $"+25% {(pt ? "Dano" : "Daño")}, +5% {TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico")}, +1 {apMax}."),
          LineaDescripcion("Energia 3", $"+40% {(pt ? "Dano" : "Daño")}, +10% {TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico")}, +2 {apMaxSinIcono}.")
        };
        if (nivelAcumulacionProtegida > 0)
        {
          int barreraExtra = nivelAcumulacionProtegida == 4 ? 6 : nivelAcumulacionProtegida > 1 ? 2 : 0;
          string formulaBarrera = $"1 + Poder ({poderActual}) + 3 x {energiaSinIcono} atual";
          if (barreraExtra > 0) { formulaBarrera += $" + {barreraExtra}"; }
          string barrera = TerminoDescripcion(TerminoDescripcionId.Barrera, pt ? "Barreira" : "Barrera", "Estado_barrera");
          lineas.Add(LineaDescripcion(pt ? "Acúmulo protegido" : "Acumulación protegida", $"{(pt ? "Recebe" : "Obtiene")} {formulaBarrera} como {barrera} {(pt ? "e" : "y")} +{tsMentalProtegida} {(pt ? "às" : "a las")} {TerminoDescripcion(TerminoDescripcionId.SalvacionMental, pt ? "resistências Mentais" : "salvaciones Mentales")} {(pt ? "até o próximo turno" : "hasta el próximo turno")}."));
          if (nivelAcumulacionProtegida == 5) { lineas.Add(LineaDescripcion(pt ? "Enquanto acumula" : "Mientras acumula", $"+1 {apMaxSinIcono}.", 1)); }
        }
        lineas.Add(LineaDescripcion("Uso", pt ? "Encerra o turno." : "Termina el turno."));
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(
          pt ? "Acumular Energia" : "Acumular Energía",
          pt ? "Concentra-se até o próximo turno para aumentar a Energia em 1." : "Se concentra hasta el próximo turno para aumentar la Energía en 1.",
          lineas);
        return;
      }
      string colorEncabezado = "#44d3ec";
      string colorValor = "#ffffff";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string iconoEnergia = "<space=0.35em><size=150%><voffset=0.34em><sprite name=\"Estado_acumularenergia\"></voffset></size><space=-0.35em>";
      string costoSuperior = $"{costoAP} {iconoAP}";
      string dcConcentracion = "10 + damage / 3";
      string dcConcentracionPt = "10 + dano / 3";
      string dcConcentracionEs = "10 + daño / 3";

      string titulo = esIngles ? "Gather Energy" : esPortugues ? "Acumular Energia" : "Acumular Energia";
      string subtitulo = esIngles
        ? "The Channeler enters concentration to increase their Energy tier at the start of the next turn."
        : esPortugues
          ? "O Canalizador entra em concentracao para aumentar seu Nivel de Energía no inicio do próximo turno."
          : "El Canalizador entra en concentracion para aumentar su Nivel de Energía al inicio de su siguiente turno.";

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += "<b>Type:</b> Self\n";
        cuerpo += "<b>Effect on cast:</b> Starts <b>Gathering</b> (1 turn)\n";
        cuerpo += "<b>If concentration is maintained:</b> +1 Energy Tier on next turn\n";
        cuerpo += "<b>Energy I:</b> +10% Damage, +5% Critical\n";
        cuerpo += "<b>Energy II:</b> +15% Damage, +1 Max AP\n";
        cuerpo += "<b>Energy III:</b> +15% Damage, +1 Max AP, +5% Critical";
      }
      else if (esPortugues)
      {
        cuerpo += "<b>Tipo:</b> Propria\n";
        cuerpo += "<b>Efeito ao ativar:</b> Aplica buff <b>Acumulando</b> (1 turno)\n";
        cuerpo += "<b>Se mantiver a concentracao:</b> +1 Nivel de Energía no próximo turno\n";
        cuerpo += "<b>Energia I:</b> +10% Dano, +5% Critico\n";
        cuerpo += "<b>Energia II:</b> +15% Dano, +1 AP Maximo\n";
        cuerpo += "<b>Energia III:</b> +15% Dano, +1 AP Maximo, +5% Critico";
      }
      else
      {
        cuerpo += "<b>Tipo:</b> Propia\n";
        cuerpo += "<b>Efecto al activar:</b> Aplica buff <b>Acumulando</b> (1 turno)\n";
        cuerpo += "<b>Si mantiene la concentracion:</b> +1 Nivel de Energía al siguiente turno\n";
        cuerpo += "<b>Energía I:</b> +10% Daño, +5% Crítico\n";
        cuerpo += "<b>Energía II:</b> +15% Daño, +1 AP Máximo\n";
        cuerpo += "<b>Energía III:</b> +15% Daño, +1 AP Máximo, +5% Crítico";
      }

      string costos = esIngles
        ? $"- Cooldown: {cooldownMax}\n- AP Cost: {costoAP} (ends turn)\n- Valour Cost: {costoPM}"
        : esPortugues
          ? $"- Recarga: {cooldownMax}\n- Custo AP: {costoAP} (termina turno)\n- Custo Valentia: {costoPM}"
          : $"- Enfriamiento: {cooldownMax}\n- Costo AP: {costoAP} (termina turno)\n- Costo Valentía: {costoPM}";

      txtDescripcion = ConstruirDescripcionEstandar(titulo, subtitulo, cuerpo, costos, "#5dade2");
      string subtituloFormato = esIngles
        ? "Start gathering energy; if concentration holds, gain +1 Energy Level next turn."
        : esPortugues
          ? "Começa a acumular energia; se mantiver concentração, ganha +1 Energia no próximo turno."
          : "Empieza a acumular energía; si mantiene concentración, gana +1 Energía el próximo turno.";

      string cuerpoFormato = "";
      if (esIngles)
      {
        cuerpoFormato += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Self buff</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>Self</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>On cast:</b></color> <color={colorValor}>{iconoEnergia} Gathering for 1 turn; ends turn</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>If maintained:</b></color> <color={colorValor}>{iconoEnergia} +1 Energy Tier next turn</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>When damaged:</b></color> <color={colorValor}>Mental Save vs DC {dcConcentracion}; on failed save loses Gathering</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energy I:</b></color> <color={colorValor}>+10% Damage, +5% Critical</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energy II:</b></color> <color={colorValor}>+15% Damage, +1 Max AP</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energy III:</b></color> <color={colorValor}>+15% Damage, +1 Max AP, +5% Critical</color>";
        if (nivelAcumulacionProtegida > 0)
        {
          cuerpoFormato += $"\n<color={colorEncabezado}><b>Protected Gathering:</b></color> <color={colorValor}>{barreraProtegida} Barrier, +{tsMentalProtegida} Mental Save{(nivelAcumulacionProtegida == 5 ? ", +1 Max AP" : "")}</color>";
        }
      }
      else if (esPortugues)
      {
        cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Auto buff</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>O próprio usuário</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Ao ativar:</b></color> <color={colorValor}>{iconoEnergia} Acumulando por 1 turno; termina o turno</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Se mantiver:</b></color> <color={colorValor}>{iconoEnergia} +1 Nível de Energía no próximo turno</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Ao receber dano:</b></color> <color={colorValor}>Resistência Mental vs CD {dcConcentracionPt}; se falhar, perde Acumulando</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energia I:</b></color> <color={colorValor}>+10% Dano, +5% Crítico</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energia II:</b></color> <color={colorValor}>+15% Dano, +1 AP Máximo</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energia III:</b></color> <color={colorValor}>+15% Dano, +1 AP Máximo, +5% Crítico</color>";
        if (nivelAcumulacionProtegida > 0)
        {
          cuerpoFormato += $"\n<color={colorEncabezado}><b>Acumulação Protegida:</b></color> <color={colorValor}>{barreraProtegida} Barreira, +{tsMentalProtegida} Resistência Mental{(nivelAcumulacionProtegida == 5 ? ", +1 AP Max" : "")}</color>";
        }
      }
      else
      {
        cuerpoFormato += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Auto buff</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>Propio usuario</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Al activar:</b></color> <color={colorValor}>{iconoEnergia} Acumulando por 1 turno; termina el turno</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Si mantiene:</b></color> <color={colorValor}>{iconoEnergia} +1 Nivel de Energía el próximo turno</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Al recibir daño:</b></color> <color={colorValor}>TS Mental vs DC {dcConcentracionEs}; si falla, pierde Acumulando</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energía I:</b></color> <color={colorValor}>+10% Daño, +5% Crítico</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energía II:</b></color> <color={colorValor}>+15% Daño, +1 AP Máximo</color>\n";
        cuerpoFormato += $"<color={colorEncabezado}><b>Energía III:</b></color> <color={colorValor}>+15% Daño, +1 AP Máximo, +5% Crítico</color>";
        if (nivelAcumulacionProtegida > 0)
        {
          cuerpoFormato += $"\n<color={colorEncabezado}><b>Acumulación Protegida:</b></color> <color={colorValor}>{barreraProtegida} Barrera, +{tsMentalProtegida} TS Mental{(nivelAcumulacionProtegida == 5 ? ", +1 AP Max" : "")}</color>";
        }
      }

      txtDescripcion =
        $"<size=115%><color=#5dade2><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n" +
        $"<color=#8f8f8f><i>{subtituloFormato}</i></color>\n\n" +
        "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n" +
        cuerpoFormato;
    }

    protected override async Task ResolverInterno(List<object> Objetivos, Casilla cas) //Esto esta hecho para que anuncie el uso de la habilidad en el Log
    {
        // El log de uso ahora está centralizado en Habilidad.Resolver
      await  base.ResolverInterno(Objetivos);
    }



    Casilla Origen;
    public override void Activar()
    {
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();

      
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;

        
    }
    
    

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla casillaObjetivo)
    {

     ClaseCanalizador scClaseCana = (ClaseCanalizador)scEstaUnidad;
     int NivelAcumulacionProtegida = scClaseCana.PASIVA_AcumulacionProtegida;
    
      if(obj is Unidad) //Acá van los efectos a Unidades.
      {

        Unidad objetivo = (Unidad)obj;
        /////////////////////////////////////////////
        //BUFF ---- Así se aplica un buff/debuff
        Buff buff = new Buff();
        buff.buffNombre = "Acumulando";
        buff.boolfDebufftBuff = true;
        buff.DuracionBuffRondas = 2;
      
       if (NivelAcumulacionProtegida > 0)
       {
      
        int factorBarrera = (int)(1 + scEstaUnidad.mod_CarPoder + 3 * scClaseCana.ObtenerEnergia());
        buff.cantBarrera += factorBarrera;
        if (NivelAcumulacionProtegida > 1) { buff.cantBarrera += 2; }
        if (NivelAcumulacionProtegida == 4) { buff.cantBarrera += 4; }
        if (NivelAcumulacionProtegida == 5) { buff.cantAPMax += 1; }


        buff.cantTsMental += 1;
        if (NivelAcumulacionProtegida > 2) {  buff.cantTsMental += 1; }

       }
       
        buff.AplicarBuff(objetivo);
        // Agrega el componente Buff al objeto objetivo y asigna la configuración del buff
        Buff buffComponent = ComponentCopier.CopyComponent(buff, objetivo.gameObject);
        objetivo.Marcar(0);
        // Mantener pose de habilidad mientras dura "Acumulando"
        var poseCtrl = objetivo.GetComponent<UnidadPoseController>();
        if (poseCtrl != null)
        {
            poseCtrl.EnterSkillPoseHold();
        }







      //Usarla termina el turno
      BattleManager.Instance.TerminarTurno();

       
      }
    }
    

    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
      //Cualquier objetivo en 1 de alcance 3 de ancho
      lObjetivosPosibles.Clear();
    
      List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasMismoLado();
     
    
      foreach(Casilla c in lCasillasafectadas)
      {
       
        
        if(c.Presente == null)
        {
            continue;
        }
        
       
        if(c.Presente.GetComponent<Unidad>() == null)
        {
            continue;
        }
           
        if(c.Presente.GetComponent<Unidad>() != null)
        {
            if(c.Presente.GetComponent<Unidad>() == scEstaUnidad)
            {
             c.ActivarCapaColorAzul();
             lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());
            }
        }

      }
    

      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = new List<Unidad>(lObjetivosPosibles);

      foreach(Unidad uni in BattleManager.Instance.lUnidadesPosiblesHabilidadActiva)
      {
      }

      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>(lObstaculosPosibles);
       
    }
 
}
