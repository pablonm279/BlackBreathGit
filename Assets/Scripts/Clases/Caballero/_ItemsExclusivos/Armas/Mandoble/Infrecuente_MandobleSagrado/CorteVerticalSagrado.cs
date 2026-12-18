using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System;

public class CorteVerticalSagrado : Habilidad
{
   

    [SerializeField] private GameObject VFXenObjetivo;
    [SerializeField] private int bonusAtaque;
    [SerializeField] private int XdDanio;
    [SerializeField] private int daniodX;
    [SerializeField] private int criticoRangoHab;//lo que resta al rango de critico del dado (mientras mayor, mas probable)
    [SerializeField] private int tipoDanio; //1: Perforante - 2: Cortante - 3: Contundente - 4: Fuego - 5: Hielo - 6: Rayo - 7: Ácido - 8: Arcano
      public override void  Awake()
    {
      nombre = "Corte Vertical Sagrado";
      costoAP = 3;
      costoPM = 0;
      Usuario = this.gameObject;
      scEstaUnidad = Usuario.GetComponent<Unidad>();
      esZonal = false;
      enArea = 0;
      esforzable = 1;
      esCargable = false;
      esMelee = true;
      esHostil = true;
      cooldownMax = 0;
      bAfectaObstaculos = true;

      bonusAtaque = 1;
      XdDanio = 2;
      daniodX = 8; //2d8
      tipoDanio = 2; //Cortante
      criticoRangoHab = 0;



       tipoPorcentaje = 1;




      imHab = Resources.Load<Sprite>("imHab/Caballero_CorteVertical");

      if (TRADU.i.nIdioma == 1)
      {
        txtDescripcion = "<color=#5dade2><b>Corte Vertical Sagrado</b></color>\n\n";
        txtDescripcion += "<i>Con el mandoble, el Caballero efectúa un ataque de arriba hacia abajo, lento, pero capaz de provocar grandes daños.</i>\n\n";
        txtDescripcion += "<i>+1d8 Daño Divino a Nomuertos y Etereos.</i>\n\n";
        txtDescripcion += $"<color=#c8c8c8><b>MELEE</b> -Ataque: <color=#ea0606>Fuerza +{bonusAtaque}</color> - Daño: Cortante 2d8- </color>\n\n";
        txtDescripcion += $"<color=#44d3ec>- Enfriamiento: {cooldownMax} \n- Costo AP: {costoAP} \n- Costo Valentía: {costoPM} </color>";
      }
      if (TRADU.i.nIdioma == 2) //Inglés
      {
        txtDescripcion = "<color=#5dade2><b>Sacred Vertical Slash</b></color>\n\n";
        txtDescripcion += "<i>With the greatsword, the Knight performs a slow downward attack, capable of inflicting great damage.</i>\n\n";
        txtDescripcion += "<i>+1d8 Divine Damage to Undead and Ethereal.</i>\n\n";
        txtDescripcion += $"<color=#c8c8c8><b>MELEE</b> -Attack: <color=#ea0606>Strength +{bonusAtaque}</color> - Damage: Slashing 2d8- </color>\n\n";
        txtDescripcion += $"<color=#44d3ec>- Cooldown: {cooldownMax} \n- AP Cost: {costoAP} \n- Valour Cost: {costoPM} </color>";
      }
      if (TRADU.i.nIdioma == 3)
      {
        txtDescripcion = "<color=#5dade2><b>Corte Vertical Sagrado</b></color>\n\n";
        txtDescripcion += "<i>Com o montante, o Cavaleiro executa um ataque de cima para baixo, lento, mas capaz de causar grandes danos.</i>\n\n";
        txtDescripcion += "<i>+1d8 Dano Divino contra Mortos-vivos e Etereos.</i>\n\n";
        txtDescripcion += $"<color=#c8c8c8><b>MELEE</b> -Ataque: <color=#ea0606>Forca +{bonusAtaque}</color> - Dano: Cortante 2d8- </color>\n\n";
        txtDescripcion += $"<color=#44d3ec>- Recarga: {cooldownMax} \n- Custo AP: {costoAP} \n- Custo Valentia: {costoPM} </color>";
      }
      ActualizarDescripcion();
    }
     public override void ActualizarDescripcion()
    {
      bool esIngles = TRADU.i != null && TRADU.i.nIdioma == 2;
      bool esPortugues = TRADU.i != null && TRADU.i.nIdioma == 3;
      bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
      StatsDescripcionUI stats = ObtenerStatsDescripcionUI();
      int criticoMin = Mathf.Clamp(19 - (stats.CriticoRango + criticoRangoHab), 2, 20);
      int criticoPorcentaje = Mathf.Clamp(21 - criticoMin, 0, 20) * 5;
      string rangoDanio = FormatearRangoDados(XdDanio, daniodX);
      string bonusTirada = FormatoModificadorDescripcion(stats.Ataque) + FormatoModificadorDescripcion(bonusAtaque);
      string colorEncabezado = "#44d3ec";
      string colorValor = "#ffffff";
      string colorFuerza = "#d9822b";
      string atributo = esIngles
        ? $"<color={colorFuerza}>Strength ({stats.Fuerza})</color>"
        : esPortugues
          ? $"<color={colorFuerza}>Forca ({stats.Fuerza})</color>"
          : $"<color={colorFuerza}>Fuerza ({stats.Fuerza})</color>";
      string titulo = esIngles ? "Sacred Vertical Slash" : esPortugues ? "Corte Vertical Sagrado" : esChino ? "神圣纵斩" : "Corte Vertical Sagrado";
      string subtitulo = esIngles ? "Heavy melee attack with Divine damage against Undead and Ethereal." : esPortugues ? "Ataque corpo a corpo pesado com dano Divino contra Mortos-vivos e Etereos." : esChino ? "沉重的近战攻击，对不死者和虚体额外造成神圣伤害。" : "Ataque melee pesado con dano Divino contra Nomuertos y Etereos.";
      string efecto = esIngles ? "Against Undead/Ethereal: +1-8 Divine" : esPortugues ? "Contra Morto-vivo/Etereo: +1-8 Divino" : esChino ? "对不死者/虚体：额外 +1-8 神圣伤害" : "Contra Nomuerto/Etereo: +1-8 Divino";
      if (esIngles)
      {
        string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Strength ({stats.Fuerza})");
        string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
        string danioCortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "Slashing damage", "dano_cortante");
        string danioDivino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "Divine damage", "dano_divino");
        string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
        txtDescripcion = ConstruirDescripcionNormalizadaIngles(
          titulo,
          "Deals extra damage to Undead and Ethereal targets.",
          new[]
          {
            LineaDescripcion("Target", ObjetivoMeleeUnitarioIngles),
            LineaDescripcion("Effect", $"On hit, deals {rangoDanio} + {fuerza} as {danioCortante}."),
            LineaDescripcion("Attack Roll", $"1d20 + {fuerza}{bonusTirada} vs {defensa}. Fumble: 10%. {critico}: {criticoPorcentaje}%.", 1),
            LineaDescripcion("Weapon effect", $"Undead and Ethereal targets suffer an additional 1-8 as {danioDivino}.")
          },
          mostrarIconoMelee: true);
        return;
      }

      if (esChino)
      {
        string fuerzaZh = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"力量（{stats.Fuerza}）");
        string defensaZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
        string cortanteZh = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "斩击伤害", "dano_cortante");
        string divinoZh = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "神圣伤害", "dano_divino");
        string criticoZh = TerminoDescripcion(TerminoDescripcionId.Critico, "暴击", "critico");
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(titulo, "对不死者和虚体目标造成额外伤害。", new[]
        {
          LineaDescripcion("目标", "1 名近战范围内的敌人"), LineaDescripcion("效果", $"命中时造成 {rangoDanio} + {fuerzaZh} 点{cortanteZh}。"),
          LineaDescripcion("攻击检定", $"1d20 + {fuerzaZh}{bonusTirada}，对抗{defensaZh}。大失败：10%。{criticoZh}：{criticoPorcentaje}%。", 1),
          LineaDescripcion("武器效果", $"不死者和虚体目标额外受到 1-8 点{divinoZh}。")
        }, mostrarIconoMelee: true); return;
      }

      if (esPortugues)
      {
        string forca = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Força ({stats.Fuerza})"); string defesa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
        string cortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "dano Cortante", "dano_cortante"); string divino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "dano Divino", "dano_divino"); string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(titulo, "Causa mais dano a Mortos-vivos e Etéreos.", new[]
        {
          LineaDescripcion("Alvo", "1 alvo em alcance corpo a corpo"), LineaDescripcion("Efeito", $"Ao acertar, causa {rangoDanio} + {forca} como {cortante}."),
          LineaDescripcion("Rolagem de Ataque", $"1d20 + {forca}{bonusTirada} vs {defesa}. Falha crítica: 10%. {critico}: {criticoPorcentaje}%.", 1),
          LineaDescripcion("Efeito da arma", $"Alvos Mortos-vivos e Etéreos sofrem 1-8 adicional como {divino}.")
        }, mostrarIconoMelee: true); return;
      }
      {
        string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, $"Fuerza ({stats.Fuerza})"); string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defensa", "IconoDefensa");
        string cortante = TerminoDescripcion(TerminoDescripcionId.DanioCortante, "daño Cortante", "dano_cortante"); string divino = TerminoDescripcion(TerminoDescripcionId.DanioDivino, "daño Divino", "dano_divino"); string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crítico", "critico");
        txtDescripcion = ConstruirDescripcionNormalizadaLocalizada(titulo, "Inflige más daño a No Muertos y Etéreos.", new[]
        {
          LineaDescripcion("Objetivo", "1 objetivo en alcance cuerpo a cuerpo"), LineaDescripcion("Efecto", $"Al impactar, inflige {rangoDanio} + {fuerza} como {cortante}."),
          LineaDescripcion("Tirada de Ataque", $"1d20 + {fuerza}{bonusTirada} vs {defensa}. Pifia: 10%. {critico}: {criticoPorcentaje}%.", 1),
          LineaDescripcion("Efecto del arma", $"Los objetivos No Muertos y Etéreos sufren 1-8 adicional como {divino}.")
        }, mostrarIconoMelee: true); return;
      }

      string cuerpo = "";
      if (esIngles)
      {
        cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> <color={colorValor}>Melee attack</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> <color={colorValor}>1 enemy in frontal melee range</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Roll:</b></color> <color={colorValor}>1d20 + {atributo}{bonusTirada} vs Defense. Fumble: 10%. Crit: {criticoPorcentaje}%</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Damage:</b></color> <color={colorValor}>{rangoDanio} + {atributo}. Type: Slashing</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Weapon effect:</b></color> <color={colorValor}>{efecto}</color>";
      }
      else if (esPortugues)
      {
        cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque corpo a corpo</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> <color={colorValor}>1 inimigo no alcance frontal corpo a corpo</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Rolagem:</b></color> <color={colorValor}>1d20 + {atributo}{bonusTirada} vs Defesa. Falha critica: 10%. Critico: {criticoPorcentaje}%</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Dano:</b></color> <color={colorValor}>{rangoDanio} + {atributo}. Tipo: Cortante</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Efeito da arma:</b></color> <color={colorValor}>{efecto}</color>";
      }
      else
      {
        cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> <color={colorValor}>Ataque melee</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> <color={colorValor}>1 enemigo en alcance melee frontal</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Tirada:</b></color> <color={colorValor}>1d20 + {atributo}{bonusTirada} vs Defensa. Pifia: 10%. Critico: {criticoPorcentaje}%</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Dano:</b></color> <color={colorValor}>{rangoDanio} + {atributo}. Tipo: Cortante</color>\n";
        cuerpo += $"<color={colorEncabezado}><b>Efecto del arma:</b></color> <color={colorValor}>{efecto}</color>";
      }

      txtDescripcion = ConstruirDescripcionTooltipNueva(titulo, subtitulo, cuerpo);
    }
    Casilla Origen;
    public override void Activar()
    {
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();

      
        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;

        
    }
    
    

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
    {
    
     if(obj is Unidad) //Acá van los efectos a Unidades.
     {
       Unidad objetivo = (Unidad)obj;
       float defensaObjetivo = objetivo.ObtenerdefensaActual();
       print("Defensa: "+ defensaObjetivo);
       
       int danioMarca = 0;


       float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
       int bonusAtaqueTotal = bonusAtaque;
       if(ChequearTieneSiguesTu(objetivo))
       {
         bonusAtaqueTotal += 5;
         danioMarca = 8;
         Destroy(objetivo.GetComponent<MarcaSiguesTu>());

         if(gameObject.GetComponent<SiguesTu>().NIVEL > 1)
         { criticoRango +=2;    }
         if(gameObject.GetComponent<SiguesTu>().NIVEL > 2)
         { danioMarca +=2;    }
        
       }
       int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, scEstaUnidad.mod_CarFuerza, bonusAtaqueTotal, criticoRango, objetivo, 1); // En habilidades caballero +1 a pifia, debilidad de Caballero
       AudioCaballero.Impacto("Sagrado", resultadoTirada);
       bool divinoAplicado = false;
       print("Resultado tirada "+resultadoTirada);


      if (resultadoTirada == -1)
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
        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza + danioMarca;

        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        danio -= danio / 2; //Reduce 50% por roce

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

        if (objetivo.TieneTag("Nomuerto") || objetivo.TieneTag("Etereo"))
        {//Si es NoMuerto o Etereo, inflige daño divino

          int daniodivino = TiradaDeDados.TirarDanio(scEstaUnidad, 1, 4);
          objetivo.RecibirDanioSinBonusElemental(daniodivino, 11, false, scEstaUnidad); //11: Daño Divino
          divinoAplicado = true;
        }

        VFXAplicar(objetivo, resultadoTirada, divinoAplicado);

      }
      else if (resultadoTirada == 2)
      {//GOLPE
        print("Golpe");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza + danioMarca;
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);

        if (objetivo.TieneTag("Nomuerto") || objetivo.TieneTag("Etereo"))
        {//Si es NoMuerto o Etereo, inflige daño divino

          int daniodivino = TiradaDeDados.TirarDanio(scEstaUnidad, 1, 8);
          objetivo.RecibirDanioSinBonusElemental(daniodivino, 11, false, scEstaUnidad); //11: Daño Divino
          divinoAplicado = true;
        }

        VFXAplicar(objetivo, resultadoTirada, divinoAplicado);

      }
      else if (resultadoTirada == 3)
      {//CRITICO
        print("Critico");

        float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + scEstaUnidad.mod_CarFuerza + danioMarca;
        danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

        objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
        
         if (objetivo.TieneTag("Nomuerto") || objetivo.TieneTag("Etereo"))
        {//Si es NoMuerto o Etereo, inflige daño divino
        
          int daniodivino = TiradaDeDados.TirarDanio(scEstaUnidad, 1, 8);
          objetivo.RecibirDanioSinBonusElemental(daniodivino, 11, true, scEstaUnidad); //11: Daño Divino
          divinoAplicado = true;
        }

        VFXAplicar(objetivo, resultadoTirada, divinoAplicado);
      }
     
        objetivo.AplicarDebuffPorAtaquesreiterados(1);
       }   
     else if (obj is Obstaculo) //Acá van los efectos a Obstaculos
     {
       Obstaculo objetivo = (Obstaculo)obj;
       //---


       float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio,daniodX)+scEstaUnidad.mod_CarFuerza;
       danio = danio/100*(100+scEstaUnidad.mod_DanioPorcentaje);
       
       objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
     }
    }
    
    void VFXAplicar(Unidad u, int resultado, bool divino)
    {
      if (u == null) return;
      GameObject objetivo = u.gameObject;
      VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_CorteVertical");
      if (VFXenObjetivo == null || objetivo == null) { return; }

      GameObject vfx = AudioCaballero.InstanciarVisual(VFXenObjetivo, objetivo.transform.position, objetivo.transform.rotation);
      vfx.transform.parent = objetivo.transform;

      Canvas canvasObjeto = vfx.GetComponentInChildren<Canvas>();
      RenderOrderHelper.OrdenarCanvasEncima(canvasObjeto, objetivo.transform, 500);

      if (!divino) return;
      float intensidad = resultado == 1 ? .62f : resultado == 3 ? 1.22f : 1f;
      Vector3 punto = VfxKit.Pecho(u, .56f);
      Color oro = new Color(.78f, .66f, .43f);
      VfxKit.Destello(punto, oro, .05f, .24f * intensidad, .16f, .34f);
      VfxKit.Rafaga(punto, oro, new Color(.82f, .78f, .64f), resultado == 3 ? 4 : 2,
          new VfxKit.Particulas { radio = .045f, velMin = .18f, velMax = .43f, tamMin = .012f,
            tamMax = .022f, vidaMin = .15f, vidaMax = .24f, ascenso = .15f, alphaPico = .47f });
    }
    bool ChequearTieneSiguesTu(Unidad obj)
    { 
      if(obj.GetComponent<MarcaSiguesTu>() != null)
      {
        if(obj.GetComponent<MarcaSiguesTu>().quienMarco == scEstaUnidad)
        {
          return true;
        }
      
      }
      return false;
    }
    //Provisorio
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    private void ObtenerObjetivos()
    {
      //Cualquier objetivo en 1 de alcance 3 de ancho
      lObjetivosPosibles.Clear();
      
      //Melee - Si está en columna 3 de su lado, aumenta el rango ignorando cada columna vacia del lado opuesto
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
       if(esMelee)//Si hab es melee, activa capa roja, de columna al alcance final, no de las otras también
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
          Casilla cas = child.GetComponent<Casilla>();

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

       //Se fija si las 3 casillas de la columna 1 están vacias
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
 
       Casilla casillaRevisar = null;
       foreach(Transform child in lado.transform)
       {
         Casilla cas = child.GetComponent<Casilla>();
         if((cas.posY == orY)&&(cas.posX == orX+1))
         {
          casillaRevisar = cas;
         }

       }

      if(casillaRevisar.Presente != null)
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
