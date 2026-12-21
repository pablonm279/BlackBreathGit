using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class AtaqueEspadaCorta : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Acido - 8: Arcano
     ClaseAcechador claseAcechador;
      public override void  Awake()
    {

      
      nombre = "Corte de Espada Corta";
      costoAP = 3;
      costoPM = 0;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      claseAcechador = scEstaUnidad as ClaseAcechador;

      esZonal = false;
      enArea = 0;
      esforzable = 1;
      esCargable = false;
      esMelee = true;
      esHostil = true;
      cooldownMax = 0;
      bAfectaObstaculos = true;

      bonusAtaque = 1;
      XdDanio = 1;
      daniodX = 6; //1d6
      tipoDanio = 2; //Cortante
      criticoRangoHab = 0;

      tipoPorcentaje = 1;

      imHab = Resources.Load<Sprite>("imHab/Acechador_EspadaCorta");
      ActualizarDescripcion();
    }
   void Start()
   {
    if (claseAcechador != null)
    { Invoke("ChequearMaestria", 0.2f); }
   }

   int damExtra;
   int danioCriticoMaestria;
     public override void ActualizarDescripcion()
  {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
      var statsUI = ObtenerStatsDescripcionUI();

      int fuerzaActual = statsUI.Fuerza;
      int ataqueActual = statsUI.Ataque;
      int criticoBaseMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
      int danioFijo = 2 + damExtra;
      string rangoDanio = FormatearRangoDados(1, 6, danioFijo);
      int criticoPorcentaje = Mathf.Clamp(21 - criticoBaseMin, 0, 20) * 5;

      int nivelMaestria = claseAcechador != null ? claseAcechador.PASIVA_MaestriaConEspadacorta : 0;
      string colorTitulo = "#5dade2";
      string colorEncabezado = "#44d3ec";
      string colorFuerza = "#d9822b";
      string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
      string costoSuperior = $"{costoAP} {iconoAP}";
      string titulo = esIngles ? "Short Sword Slash" : esPortugues ? "Corte de Espada Curta" : "Corte de Espada Corta";
      string subtitulo = esIngles
        ? "Melee cut against one frontal target."
        : esPortugues
          ? "Corte corpo a corpo contra um alvo frontal."
          : "Corte melee contra un objetivo frontal.";
      string atributo = esIngles
        ? $"<color={colorFuerza}>Strength ({fuerzaActual})</color>"
        : esPortugues
          ? $"<color={colorFuerza}>Forca ({fuerzaActual})</color>"
          : $"<color={colorFuerza}>Fuerza ({fuerzaActual})</color>";
      string bonusTirada = TextoModificadorDescripcion(ataqueActual) + TextoModificadorDescripcion(bonusAtaque);

      if (esIngles)
      {
        string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Strength ({fuerzaActual})");
        string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
        string danioCortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "Slashing damage", "dano_cortante");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
        var lineas = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("Target", ObjetivoMeleeUnitarioIngles),
          LineaDescripcion("Effect", $"On hit, deals {rangoDanio} + {fuerza} as {danioCortante}."),
          LineaDescripcion("Attack Roll", $"1d20 + {fuerza}{bonusTirada} vs {defensa}. Fumble: 5%. {critico}: {criticoPorcentaje}%.")
        };
        if (nivelMaestria > 0)
        {
          lineas.Add(LineaDescripcion("Passive", $"Short Sword Mastery (Tier {nivelMaestria})."));
        }
        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          "Short Sword Slash",
          "Slashes one target with a short sword.",
          lineas,
          mostrarIconoMelee: true);
        return;
      }

      if (esChino)
      {
        string fuerzaZh = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"力量（{fuerzaActual}）");
        string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
        string danoZh = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "斩击伤害", "dano_cortante");
        string criticoZh = TerminoDescripcion(TerminoDescripcionId.Critico, "暴击", "critico");
        var lineasZh = new List<LineaDescripcionNormalizada>
        {
          LineaDescripcion("目标", "1 名近战范围内的敌人"),
          LineaDescripcion("效果", $"命中时造成 {rangoDanio} + {fuerzaZh} 点{danoZh}。"),
          LineaDescripcion("攻击检定", $"1d20 + {fuerzaZh}{bonusTirada}，对抗{defensaZh}。大失败：5%。{criticoZh}：{criticoPorcentaje}%。")
        };
        if (nivelMaestria > 0)
        {
          lineasZh.Add(LineaDescripcion("被动", $"短剑精通（等级 {nivelMaestria}）。"));
        }
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada("短剑斩击", "用短剑斩击一个目标。", lineasZh, mostrarIconoMelee: true);
        return;
      }

      if (esPortugues)
      {
        string forca = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Força ({fuerzaActual})"); string defesa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa"); string dano = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "dano Cortante", "dano_cortante"); string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        var lineas = new List<LineaDescripcionNormalizada> { LineaDescripcion("Alvo", "1 alvo em alcance corpo a corpo"), LineaDescripcion("Efeito", $"Ao acertar, causa {rangoDanio} + {forca} como {dano}."), LineaDescripcion("Rolagem de Ataque", $"1d20 + {forca}{bonusTirada} vs {defesa}. Falha crítica: 5%. {critico}: {criticoPorcentaje}%.") };
        if (nivelMaestria > 0) lineas.Add(LineaDescripcion("Passiva", $"Maestria com Espada Curta (Nível {nivelMaestria})."));
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada("Corte com Espada Curta", "Ataca um alvo com a espada curta.", lineas, mostrarIconoMelee: true); return;
      }
      {
        string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Fuerza ({fuerzaActual})"); string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa"); string dano = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "daño Cortante", "dano_cortante"); string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        var lineas = new List<LineaDescripcionNormalizada> { LineaDescripcion("Objetivo", "1 objetivo en alcance cuerpo a cuerpo"), LineaDescripcion("Efecto", $"Al impactar, inflige {rangoDanio} + {fuerza} como {dano}."), LineaDescripcion("Tirada de Ataque", $"1d20 + {fuerza}{bonusTirada} vs {defensa}. Pifia: 5%. {critico}: {criticoPorcentaje}%.") };
        if (nivelMaestria > 0) lineas.Add(LineaDescripcion("Pasiva", $"Maestría con Espada Corta (Nivel {nivelMaestria})."));
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada("Corte con Espada Corta", "Ataca a un objetivo con la espada corta.", lineas, mostrarIconoMelee: true); return;
      }

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Melee attack\n";
        cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> 1 enemy in frontal melee range\n";
        cuerpo += $"<color={colorEncabezado}><b>Roll:</b></color> 1d20 + {atributo}{bonusTirada} vs Defense\n";
        cuerpo += $"<color={colorEncabezado}><b>Fumble:</b></color> 5%   <color={colorEncabezado}><b>Crit:</b></color> {criticoPorcentaje}%\n";
        cuerpo += $"<color={colorEncabezado}><b>Damage:</b></color> {rangoDanio} + {atributo}. <color={colorEncabezado}><b>Type:</b></color> Slashing";
        if (nivelMaestria > 0)
        {
          cuerpo += $"\n<color={colorEncabezado}><b>Passive:</b></color> Short Sword Mastery (Tier {nivelMaestria})";
        }
      }
      else if (esPortugues)
      {
        cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Ataque corpo a corpo\n";
        cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> 1 inimigo no alcance frontal corpo a corpo\n";
        cuerpo += $"<color={colorEncabezado}><b>Rolagem:</b></color> 1d20 + {atributo}{bonusTirada} vs Defesa\n";
        cuerpo += $"<color={colorEncabezado}><b>Falha critica:</b></color> 5%   <color={colorEncabezado}><b>Critico:</b></color> {criticoPorcentaje}%\n";
        cuerpo += $"<color={colorEncabezado}><b>Dano:</b></color> {rangoDanio} + {atributo}. <color={colorEncabezado}><b>Tipo:</b></color> Cortante";
        if (nivelMaestria > 0)
        {
          cuerpo += $"\n<color={colorEncabezado}><b>Passiva:</b></color> Maestria com Espada Curta (Tier {nivelMaestria})";
        }
      }
      else
      {
        cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Ataque melee\n";
        cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> 1 enemigo en alcance melee frontal\n";
        cuerpo += $"<color={colorEncabezado}><b>Tirada:</b></color> 1d20 + {atributo}{bonusTirada} vs Defensa\n";
        cuerpo += $"<color={colorEncabezado}><b>Pifia:</b></color> 5%   <color={colorEncabezado}><b>Crítico:</b></color> {criticoPorcentaje}%\n";
        cuerpo += $"<color={colorEncabezado}><b>Daño:</b></color> {rangoDanio} + {atributo}. <color={colorEncabezado}><b>Tipo:</b></color> Cortante";
        if (nivelMaestria > 0)
        {
          cuerpo += $"\n<color={colorEncabezado}><b>Pasiva:</b></color> Maestria con Espada Corta (Tier {nivelMaestria})";
        }
      }

      txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size><pos=74%><color=#c8c8c8>{costoSuperior}</color>\n\n";
      txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
      txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
      txtDescripcion += cuerpo;
  }

    private string TextoModificadorDescripcion(int valor)
    {
      if (valor > 0) { return $" + {valor}"; }
      if (valor < 0) { return $" - {Mathf.Abs(valor)}"; }
      return "";
    }
    Casilla Origen;
    public override void Activar()
    {
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();

      
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;

        
    }
    
    
    void ChequearMaestria()
    {
      int NivelMaestria = claseAcechador.PASIVA_MaestriaConEspadacorta;

      if (NivelMaestria == 1)
      {
      bonusAtaque = 1;
      damExtra += 2;
      if (TRADU.i.nIdioma == 1)
      {
        txtDescripcion += "\n\n<i>Maestría con Espada Corta agrega: +1 Ataque +2 Daño.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 2)
      {
        txtDescripcion += "\n\n<i>Short Sword Mastery adds: +1 Attack +2 Damage.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 3)
      {
        txtDescripcion += "\n\n<i>Maestria com Espada Curta adiciona: +1 Ataque +2 Dano.</i>\n\n";
      }
      if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        txtDescripcion += "\n\n<i>短剑精通提供：攻击 +1，伤害 +2。</i>\n\n";
      }
      }
      else if (NivelMaestria == 2)
      {
      bonusAtaque = 1;
      damExtra += 2;
      criticoRangoHab = 1;
      if (TRADU.i.nIdioma == 1)
      {
        txtDescripcion += "\n\n<i>Maestría con Espada Corta agrega: +1 Ataque +2 Dañio +5% Crítico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 2)
      {
        txtDescripcion += "\n\n<i>Short Sword Mastery adds: +1 Attack +2 Damage +5% Critical.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 3)
      {
        txtDescripcion += "\n\n<i>Maestria com Espada Curta adiciona: +1 Ataque +2 Dano +5% Critico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        txtDescripcion += "\n\n<i>短剑精通提供：攻击 +1，伤害 +2，暴击 +5%。</i>\n\n";
      }
      }
      else if (NivelMaestria == 3)
      {
      bonusAtaque = 1;
      damExtra += 2;
      criticoRangoHab = 1;
      danioCriticoMaestria = 10;
      if (TRADU.i.nIdioma == 1)
      {
        txtDescripcion += "\n\n<i>Maestría con Espada Corta agrega: +1 Ataque +2 Daño +5% Crítico, +10% Daño Crítico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 2)
      {
        txtDescripcion += "\n\n<i>Short Sword Mastery adds: +1 Attack +2 Damage +5% Critical, +10% Critical Damage.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 3)
      {
        txtDescripcion += "\n\n<i>Maestria com Espada Curta adiciona: +1 Ataque +2 Dano +5% Critico, +10% Dano Critico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        txtDescripcion += "\n\n<i>短剑精通提供：攻击 +1，伤害 +2，暴击 +5%，暴击伤害 +10%。</i>\n\n";
      }
      }
      else if (NivelMaestria == 4)
      {
      bonusAtaque = 1;
      damExtra += 4;
      criticoRangoHab = 2;
      danioCriticoMaestria = 10;
      if (TRADU.i.nIdioma == 1)
      {
        txtDescripcion += "\n\n<i>Maestría con Espada Corta agrega: +1 Ataque +4 Daño +10% Crítico, +10% Daño Crítico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 2)
      {
        txtDescripcion += "\n\n<i>Short Sword Mastery adds: +1 Attack +4 Damage +10% Critical, +10% Critical Damage.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 3)
      {
        txtDescripcion += "\n\n<i>Maestria com Espada Curta adiciona: +1 Ataque +4 Dano +10% Critico, +10% Dano Critico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        txtDescripcion += "\n\n<i>短剑精通提供：攻击 +1，伤害 +4，暴击 +10%，暴击伤害 +10%。</i>\n\n";
      }
      }
      else if (NivelMaestria == 5)
      {
      bonusAtaque = 2;
      damExtra += 4;
      criticoRangoHab = 1;
      danioCriticoMaestria = 10;
      if (TRADU.i.nIdioma == 1)
      {
        txtDescripcion += "\n\n<i>Maestría con Espada Corta agrega: +2 Ataque +4 Daño +5% Crítico, +10% Daño Crítico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 2)
      {
        txtDescripcion += "\n\n<i>Short Sword Mastery adds: +2 Attack +4 Damage +5% Critical, +10% Critical Damage.</i>\n\n";
      }
      if (TRADU.i.nIdioma == 3)
      {
        txtDescripcion += "\n\n<i>Maestria com Espada Curta adiciona: +2 Ataque +4 Dano +5% Critico, +10% Dano Critico.</i>\n\n";
      }
      if (TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
      {
        txtDescripcion += "\n\n<i>短剑精通提供：攻击 +2，伤害 +4，暴击 +5%，暴击伤害 +10%。</i>\n\n";
      }
      }
      ActualizarDescripcion();
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
  {

    if (obj is Unidad) //Aca van los efectos a Unidades.
    {
      Unidad objetivo = (Unidad)obj;
      float defensaObjetivo = objetivo.ObtenerdefensaActual();
      print("Defensa: " + defensaObjetivo);

      int danioMarca = 0;


      float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;

      // En la lección, el primer corte hiere al ballestero y el segundo lo remata.
      var tutorial = BattleManager.Instance.scTutorialCombate;
      bool corteGuiado = tutorial != null && tutorial.GuiandoEspadaCorta && objetivo.uNombre == "Rufián con Ballesta";
      if (corteGuiado) tirada = 10;
      int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaque, criticoRango, objetivo, 0);
      print("Resultado tirada " + resultadoTirada);


      if (corteGuiado)
      {
        float vida = objetivo.HP_actual;
        float danio = tutorial.GuiandoRemate ? vida : Mathf.Floor(vida * 2f / 3f);
        objetivo.RecibirDanio(danio + objetivo.ObtenerArmaduraActual(), tipoDanio, false, scEstaUnidad);
        VFXAplicar(objetivo.gameObject, resultadoTirada);
      }
      else if (resultadoTirada == -1)
      {//PIFIA 
        print("Pifia");
        objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
        //BattleManager.Instance.TerminarTurno(); //Al ser Pifia, termina el turno.
        scEstaUnidad.EstablecerAPActualA(0);
      }
      else if (resultadoTirada == 0)
      {//FALLO
        print("Fallo");
        objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);

      }
      else if (resultadoTirada == 1)
      {//ROCE
        print("Roce");
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + 2 + damExtra + scEstaUnidad.mod_CarFuerza + danioMarca;

        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

        VFXAplicar(objetivo.gameObject, resultadoTirada);
      }
      else if (resultadoTirada == 2)
      {//GOLPE
        print("Golpe");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + 2 + damExtra + scEstaUnidad.mod_CarFuerza + danioMarca;
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
        VFXAplicar(objetivo.gameObject, resultadoTirada);
      }
      else if (resultadoTirada == 3)
      {//CRITICO
        print("Crítico");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + 2 + damExtra + scEstaUnidad.mod_CarFuerza + danioMarca;
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje + danioCriticoMaestria);

        objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
        VFXAplicar(objetivo.gameObject, resultadoTirada);
      }

      objetivo.AplicarDebuffPorAtaquesreiterados(1);
    }
    else if (obj is Obstaculo) //Aca van los efectos a Obstaculos
    {
      Obstaculo objetivo = (Obstaculo)obj;
      //---


      float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + 2 + damExtra + scEstaUnidad.mod_CarFuerza;
      danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

      objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
    }
  }
    
     void VFXAplicar(GameObject objetivo, int resultado)
    {
      UnidadAnimacionIlustrada motor = SecuenciaAcechador.Motor(scEstaUnidad);
      bool emboscada = motor != null && motor.EsImpactoVfxEmboscada(this);
      var unidadObjetivo = objetivo.GetComponent<Unidad>();
      bool corteBasico = !emboscada && unidadObjetivo && motor != null && motor.EsImpactoVfxEspadaBasica(this);
      if (emboscada) AcechadorVfx.ImpactoEspadaDesdeSigilo(unidadObjetivo, resultado);
      if (corteBasico) AcechadorVfx.ImpactoCorteEspadaBasica(scEstaUnidad, unidadObjetivo, resultado);
      VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_AtaqueEspadaCorta");

    GameObject vfx = AudioClases.Visual(VFXenObjetivo, objetivo.transform.position, Quaternion.identity /*objetivo.transform.rotation*/);
    vfx.transform.parent = objetivo.transform;
    if (emboscada || corteBasico) VFXSoloSonido.OcultarVisuales(vfx);
     
   //Esto pone en la capa del canvas de la unidad afectada +1, para que se vea encima
   Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
   RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, vfx.transform.parent, 5);  

    }
   
    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
      //Cualquier objetivo en 1 de alcance 3 de ancho
      lObjetivosPosibles.Clear();
      
      //Melee - Si esta en columna 3 de su lado, aumenta el rango ignorando cada columna vacia del lado opuesto
      int rangoPlus = 0;
   
      if(esMelee) 
      {
        if(Usuario.GetComponent<Unidad>().CasillaPosicion.posX == 3)
        {
           rangoPlus = AumentarRangoMelee();
        }

        if (TieneObstaculooUnidadAdelanteDeSuLado() != 0)
        {
          rangoPlus ++;
        }
      }
      List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasRango(1+rangoPlus,1);
    
      foreach(Casilla c in lCasillasafectadas)
      {
       
       
       c.ActivarCapaColorRojo();
       if(esMelee)//Si hab es melee, activa capa roja, de columna al alcance final, no de las otras tambien
       {
         if(c.transform.GetChild(2).gameObject.activeInHierarchy){ c.DesactivarCapaColorRojo();}
       } 



        if(c.Presente == null)
        {
            continue;
        }
        
        if(!bAfectaObstaculos) //Si no afecta obstaculos se descarta la casilla si no hay unidad, si afecta obstaculo se descarta si tampoco hay obstaculo
        {
           if(c.Presente.GetComponent<Unidad>() == null)
           {
            continue;
           }
             if(c.Presente.GetComponent<Unidad>() != null)
           {
             lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());;
           }
          

        }
        else
        {
           if(c.Presente.GetComponent<Unidad>() == null && c.Presente.GetComponent<Obstaculo>() == null)
           {
            continue;
           }

           if(c.Presente.GetComponent<Unidad>() != null)
           {
             lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());;
           }

           if(c.Presente.GetComponent<Obstaculo>() != null)
           {
             lObstaculosPosibles.Add(c.Presente.GetComponent<Obstaculo>());;
           }

        }

      }
    

      if (BattleManager.Instance.scTutorialCombate?.GuiandoEspadaCorta == true)
      {
        lObjetivosPosibles.RemoveAll(unidad => unidad.uNombre != "Rufián con Ballesta" || unidad.HP_actual <= 0f
          || unidad.estado_Volando || unidad.ObtenerEstaEscondido() > 0);
        lObstaculosPosibles.Clear();
      }

      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = new List<Unidad>(lObjetivosPosibles);

      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
      BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>(lObstaculosPosibles);
       
    
        



      
         
    }

    private int AumentarRangoMelee() //aumenta el rango melee si no hay nada en frente ni filas adyacentes al origen de la habilidad
    {
     
      LadoManager scLado = Origen.ladoOpuesto.GetComponent<LadoManager>();

      int posYorigen = scEstaUnidad.CasillaPosicion.posY;
      

      List<Casilla> casillasAdyacentesyFrenteColumna1 = new List<Casilla>();
      List<Casilla> casillasAdyacentesyFrenteColumna2 = new List<Casilla>();
    
      foreach(Transform child in Origen.ladoOpuesto.transform) //Itera en cada casilla del lado opuesto
      {
          if (!child.TryGetComponent(out Casilla cas))
          {
             continue;
          }

          if(cas.posX == 3) //Columna 1 (frente)
          {
             int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal
            
             if(calculo < 2)
             {
               casillasAdyacentesyFrenteColumna1.Add(cas);
             }
          }

          if(cas.posX == 2) //Columna 2 (medio)
          {
             int calculo = Math.Abs(cas.posY - posYorigen); //distancia en Y al origen para calcular adyacentes o frontal
            
             if(calculo < 2)
             {
               casillasAdyacentesyFrenteColumna2.Add(cas);
             }
          }

        
      }

       //Se fija si las 3 casillas de la columna 1 estan vacias
       foreach(Casilla cas in casillasAdyacentesyFrenteColumna1)
       {
          if(cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad)) //si alguna de las 3 tiene algo, no aumenta el rango melee
          {
            return 0;
          }
       }
               foreach(Casilla casOsc in casillasAdyacentesyFrenteColumna1) //si ninguna de las tres tiene algo, las oscurece
               {  casOsc.ActivarCapaColorNegro(); }



       

       foreach(Casilla cas in casillasAdyacentesyFrenteColumna2) 
       {
          if(cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad)) //y si alguna de las 3 tiene algo, aumenta solo en 1
          {
            return 1;
          }
       }
               foreach(Casilla casOsc in casillasAdyacentesyFrenteColumna2) //si ninguna de las tres tiene algo, las oscurece
               {  casOsc.ActivarCapaColorNegro(); }




       return 2; //si ninguna de las 2 columnas tiene algo, aumenta al maximo
    }

  int TieneObstaculooUnidadAdelanteDeSuLado()
    {
      int orX = Origen.posX;
      int orY = Origen.posY;
      GameObject lado = Origen.ladoGO;

      
      if(orX != 2) //Solamente util en la columna del medio
      {
         return 0;
      }
 
      Casilla casillaRevisar = lado.GetComponent<LadoManager>().ObtenerCasillaPorIndex(orX + 1, orY);
      if(casillaRevisar != null && casillaRevisar.Presente != null)
      {
        if(casillaRevisar.Presente.GetComponent<Unidad>() != null)
        {
          return 1; //Devuelve 1 si es unidad
        }

        if(casillaRevisar.Presente.GetComponent<Obstaculo>() != null)
        {
           if(casillaRevisar.Presente.GetComponent<Obstaculo>().bPermiteAtacarDetras)
          {
            return 2; //Devuelve 2 si es obstaculo
          }
          else{ return 0;}
        }
      }
      return 0; //Devuelve 0 si no hay nada 
    }
}






