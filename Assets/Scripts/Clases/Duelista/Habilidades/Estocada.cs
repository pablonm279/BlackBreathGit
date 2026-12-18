using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class Estocada : Habilidad
{
    [SerializeField] protected GameObject VFXenObjetivo;
    [SerializeField] protected int bonusAtaque;
    [SerializeField] protected int XdDanio;
    [SerializeField] protected int daniodX;
    [SerializeField] protected int criticoRangoHab;
    [SerializeField] protected int tipoDanio; //1: Cortante - 2: Perforante - 3: Contundente

    Casilla Origen;
    private List<Unidad> lObjetivosPosibles = new List<Unidad>();
    private List<Obstaculo> lObstaculosPosibles = new List<Obstaculo>();

    public override void Awake()
    {
        nombre = "Estocada";
        costoAP = 3;
        costoPM = 0;
        Usuario = gameObject;
        scEstaUnidad = Usuario.GetComponent<Unidad>();
        esZonal = false;
        enArea = 0;
        esforzable = 1;
        esCargable = false;
        esMelee = true;
        esHostil = true;
        cooldownMax = 0;
        bAfectaObstaculos = true;
        tipoPorcentaje = 1;
        bonusAtaque = 0;
        XdDanio = 1;
        daniodX = 8;
        tipoDanio = 2;
        criticoRangoHab = 0;
        penetracionArmadura = 2;

        imHab = Resources.Load<Sprite>("imHab/Duelista_Estocada");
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
        var statsUI = ObtenerStatsDescripcionUI();

        int fuerzaActual = statsUI.Fuerza;
        int agilidadActual = statsUI.Agilidad;
        int atributoMixtoActual = ObtenerAtributoMixto(fuerzaActual, agilidadActual);
        int ataqueActual = statsUI.Ataque;
        int criticoBaseMin = Mathf.Clamp(19 - (statsUI.CriticoRango + criticoRangoHab), 2, 20);
        int criticoPorcentaje = Mathf.Clamp(21 - criticoBaseMin, 0, 20) * 5;
        string rangoDanio = FormatearRangoDados(1, 8);
        string colorTitulo = "#5dade2";
        string colorEncabezado = "#44d3ec";
        string colorFuerza = "#d9822b";
        string colorAgilidad = "#7fa35a";
        string iconoAP = "<space=0.55em><size=150%><voffset=0.34em><sprite name=\"ap\"></voffset></size><space=-0.35em>";
        string costoSuperior = $"{costoAP} {iconoAP}";
        string atributo = esIngles
            ? $"<color={colorFuerza}>Strength</color>/<color={colorAgilidad}>Agility</color> ({atributoMixtoActual})"
            : esPortugues
                ? $"<color={colorFuerza}>Forca</color>/<color={colorAgilidad}>Agilidade</color> ({atributoMixtoActual})"
                : $"<color={colorFuerza}>Fuerza</color>/<color={colorAgilidad}>Agilidad</color> ({atributoMixtoActual})";
        string bonusTirada = TextoModificadorDescripcion(ataqueActual) + TextoModificadorDescripcion(bonusAtaque);

        if (esIngles)
        {
            string fuerza = TerminoDescripcion(TerminoDescripcionId.Fuerza, "Strength");
            string agilidad = TerminoDescripcion(TerminoDescripcionId.Agilidad, "Agility");
            string atributoMixto = $"{fuerza}/{agilidad} ({TerminoDescripcion(TerminoDescripcionId.ValorAtributo, atributoMixtoActual.ToString())})";
            string rangoDanioTermino = TerminoDescripcion("dice:1:8", rangoDanio);
            string criticoTermino = TerminoDescripcion(TerminoDescripcionId.Critico, $"{criticoPorcentaje}%");
            string pifiaTermino = TerminoDescripcion(TerminoDescripcionId.Pifia, "5%");
            string penetracionTermino = TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura, penetracionArmadura.ToString());
            string esfuerzoTermino = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, esforzable.ToString());
            string defensa = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defense", "IconoDefensa");
            string critico = TerminoDescripcion(TerminoDescripcionId.Critico, "Crit", "critico");
            string danioPerforante = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "Piercing damage", "dano_perforante");
            string penetracion = TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura, "Armor Penetration", "IconoArmadura");
            txtDescripcion = ConstruirDescripcionGrilla(
                "Thrust",
                "A precise thrust that pierces armor.",
                new List<LineaDescripcionNormalizada>
                {
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Danio, "Damage"), $"{rangoDanioTermino} + {atributoMixto} {danioPerforante}"),
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Objetivo, "Targeting"), "Melee range"),
                    LineaDescripcion("", ""),
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.TiradaDeAtaque, "Attack Roll"), $"1d20 + {atributoMixto}{bonusTirada} vs {defensa}"),
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Critico, "Crit") + " / " + TerminoDescripcion(TerminoDescripcionId.Pifia, "Fumble"), $"{criticoTermino} / {pifiaTermino}"),
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura, "Penetration"), penetracionTermino),
                    LineaDescripcion("", ""),
                    LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Esfuerzo, "Effort"), $"Up to {esfuerzoTermino} AP")
                },
                notaPie: $"Scales with half {fuerza} + half {agilidad}, rounded up.",
                mostrarIconoMelee: true);
            return;
        }

        if (TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado)
        {
            string fuerzaZh = TerminoDescripcion(TerminoDescripcionId.Fuerza, "力量");
            string agiZh = TerminoDescripcion(TerminoDescripcionId.Agilidad, "敏捷");
            string mixZh = AtributoMixtoGrilla(fuerzaZh, agiZh, atributoMixtoActual);
            string defZh = TerminoDescripcion(TerminoDescripcionId.Defensa, "防御", "IconoDefensa");
            string danoZh = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "穿刺伤害", "dano_perforante");
            txtDescripcion = ConstruirDescripcionGrilla(
                "突刺",
                "精准的一击，可以穿透护甲。",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Danio, $"{TerminoDescripcion("dice:1:8", rangoDanio)} + {mixZh} {danoZh}"),
                    FilaGrilla(EtiquetaGrilla.Objetivo, "近战范围"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.TiradaAtaque, $"1d20 + {mixZh}{bonusTirada} 对抗{defZh}"),
                    FilaCriticoPifiaGrilla(criticoPorcentaje),
                    FilaGrilla(EtiquetaGrilla.Penetracion, TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura, penetracionArmadura.ToString())),
                    HuecoGrilla(),
                    FilaEsfuerzoGrilla(esforzable)
                },
                notaPie: NotaEscaladoMixtoGrilla(fuerzaZh, agiZh),
                mostrarIconoMelee: true);
            return;
        }

        if (esPortugues)
        {
            string forca = TerminoDescripcion(TerminoDescripcionId.Fuerza, "Força");
            string agi = TerminoDescripcion(TerminoDescripcionId.Agilidad, "Agilidade");
            string mix = AtributoMixtoGrilla(forca, agi, atributoMixtoActual);
            string def = TerminoDescripcion(TerminoDescripcionId.Defensa, "Defesa", "IconoDefensa");
            string dano = TerminoDescripcion(TerminoDescripcionId.DanioPerforante, "dano Perfurante", "dano_perforante");
            txtDescripcion = ConstruirDescripcionGrilla(
                "Estocada",
                "Uma estocada precisa que perfura armadura.",
                new List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Danio, $"{TerminoDescripcion("dice:1:8", rangoDanio)} + {mix} {dano}"),
                    FilaGrilla(EtiquetaGrilla.Objetivo, "Corpo a corpo"),
                    HuecoGrilla(),
                    FilaGrilla(EtiquetaGrilla.TiradaAtaque, $"1d20 + {mix}{bonusTirada} vs {def}"),
                    FilaCriticoPifiaGrilla(criticoPorcentaje),
                    FilaGrilla(EtiquetaGrilla.Penetracion, TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura, penetracionArmadura.ToString())),
                    HuecoGrilla(),
                    FilaEsfuerzoGrilla(esforzable)
                },
                notaPie: NotaEscaladoMixtoGrilla(forca, agi),
                mostrarIconoMelee: true);
            return;
        }
        { string fuerza=TerminoDescripcion(TerminoDescripcionId.Fuerza,"Fuerza"); string agi=TerminoDescripcion(TerminoDescripcionId.Agilidad,"Agilidad"); string mix=$"{fuerza}/{agi} ({TerminoDescripcion(TerminoDescripcionId.ValorAtributo,atributoMixtoActual.ToString())})"; string rangoT=TerminoDescripcion("dice:1:8",rangoDanio); string critT=TerminoDescripcion(TerminoDescripcionId.Critico,$"{criticoPorcentaje}%"); string pifiaT=TerminoDescripcion(TerminoDescripcionId.Pifia,"5%"); string penT=TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura,penetracionArmadura.ToString()); string espT=TerminoDescripcion(TerminoDescripcionId.PuntosAccion,esforzable.ToString()); string def=TerminoDescripcion(TerminoDescripcionId.Defensa,"Defensa","IconoDefensa"); string crit=TerminoDescripcion(TerminoDescripcionId.Critico,"Crítico","critico"); string dano=TerminoDescripcion(TerminoDescripcionId.DanioPerforante,"daño Perforante","dano_perforante"); string pen=TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura,"Penetración de Armadura","IconoArmadura"); txtDescripcion=ConstruirDescripcionGrilla("Estocada","Una estocada precisa que perfora armadura.",new List<LineaDescripcionNormalizada>{LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Danio,"Daño"),$"{rangoT} + {mix} {dano}"),LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Objetivo,"Objetivo"),"Cuerpo a cuerpo"),LineaDescripcion("",""),LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.TiradaDeAtaque,"Tirada"),$"1d20 + {mix}{bonusTirada} vs {def}"),LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Critico,"Crítico")+"/"+TerminoDescripcion(TerminoDescripcionId.Pifia,"Pifia"),$"{critT} / {pifiaT}"),LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.PenetracionArmadura,"Penetración"),penT),LineaDescripcion("",""),LineaDescripcion(TerminoDescripcion(TerminoDescripcionId.Esfuerzo,"Esfuerzo"),$"Hasta {espT} AP")},notaPie:$"Escala con mitad de {fuerza} + mitad de {agi}, redondeado hacia arriba.",mostrarIconoMelee:true); return; }

        string cuerpo = "";
        if (esIngles)
        {
            cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Melee attack\n";
            cuerpo += $"<color={colorEncabezado}><b>Target:</b></color> 1 enemy in front range\n";
            cuerpo += $"<color={colorEncabezado}><b>Roll:</b></color> 1d20 + {atributo}{bonusTirada} vs Defense\n";
            cuerpo += $"<color={colorEncabezado}><b>Fumble:</b></color> 5%   <color={colorEncabezado}><b>Crit:</b></color> {criticoPorcentaje}%\n";
            cuerpo += $"<color={colorEncabezado}><b>Damage:</b></color> {rangoDanio} + {atributo}. <color={colorEncabezado}><b>Type:</b></color> Piercing\n";
            cuerpo += $"<color={colorEncabezado}><b>Armor Penetration:</b></color> {penetracionArmadura}\n";
            cuerpo += $"<color={colorEncabezado}><b>Scaling:</b></color> half Strength + half Agility, rounded up\n";
            cuerpo += $"<color={colorEncabezado}><b>Effortable:</b></color> yes ({esforzable})";
        }
        else if (esPortugues)
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Ataque melee\n";
            cuerpo += $"<color={colorEncabezado}><b>Alvo:</b></color> 1 inimigo em alcance frontal\n";
            cuerpo += $"<color={colorEncabezado}><b>Rolagem:</b></color> 1d20 + {atributo}{bonusTirada} vs Defesa\n";
            cuerpo += $"<color={colorEncabezado}><b>Falha critica:</b></color> 5%   <color={colorEncabezado}><b>Critico:</b></color> {criticoPorcentaje}%\n";
            cuerpo += $"<color={colorEncabezado}><b>Dano:</b></color> {rangoDanio} + {atributo}. <color={colorEncabezado}><b>Tipo:</b></color> Perfurante\n";
            cuerpo += $"<color={colorEncabezado}><b>Penetracao de armadura:</b></color> {penetracionArmadura}\n";
            cuerpo += $"<color={colorEncabezado}><b>Escala:</b></color> metade de Forca + metade de Agilidade, arredondando para cima\n";
            cuerpo += $"<color={colorEncabezado}><b>Esforcavel:</b></color> sim ({esforzable})";
        }
        else
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Ataque melee\n";
            cuerpo += $"<color={colorEncabezado}><b>Objetivo:</b></color> 1 enemigo en alcance frontal\n";
            cuerpo += $"<color={colorEncabezado}><b>Tirada:</b></color> 1d20 + {atributo}{bonusTirada} vs Defensa\n";
            cuerpo += $"<color={colorEncabezado}><b>Pifia:</b></color> 5%   <color={colorEncabezado}><b>Crítico:</b></color> {criticoPorcentaje}%\n";
            cuerpo += $"<color={colorEncabezado}><b>Daño:</b></color> {rangoDanio} + {atributo}. <color={colorEncabezado}><b>Tipo:</b></color> Perforante\n";
            cuerpo += $"<color={colorEncabezado}><b>Penetracion de armadura:</b></color> {penetracionArmadura}\n";
            cuerpo += $"<color={colorEncabezado}><b>Escala:</b></color> mitad Fuerza + mitad Agilidad, redondeando hacia arriba\n";
            cuerpo += $"<color={colorEncabezado}><b>Esforzable:</b></color> si ({esforzable})";
        }

        string titulo = esIngles ? "Thrust" : esPortugues ? "Estocada" : "Estocada";
        string subtitulo = esIngles
            ? "Precise melee thrust with armor penetration."
            : esPortugues
                ? "Estocada melee precisa com penetracao de armadura."
                : "Estocada melee precisa con penetracion de armadura.";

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
    public override void Activar()
    {
        Origen = Usuario.GetComponent<Unidad>().CasillaPosicion;
        ObtenerObjetivos();

        BattleManager.Instance.SeleccionandoObjetivo = true;
        BattleManager.Instance.HabilidadActiva = this;
    }

    private UnidadPoseController posePasada;
    private UnidadAnimacionIlustrada ilustracionPasada;
    private CorteFilaEstoqueFx estelaPasada;
    private Vector3 origenPunta;
    private Vector3 direccionPasada;
    private Vector3 contactoPasada;
    private Vector3 fondoPasada;

    protected override async Task ResolverInterno(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        try
        {
            await base.ResolverInterno(objetivos, casillaOrigenTrampas);
        }
        finally
        {
            TerminarPasada();
        }
    }

    protected override async Task EsperarPreImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        Unidad blanco = objetivos?.Count == 1 ? objetivos[0] as Unidad : null;
        Casilla casilla = blanco != null ? blanco.CasillaPosicion : null;
        UnidadPoseController pose = scEstaUnidad != null ? scEstaUnidad.GetComponent<UnidadPoseController>() : null;
        UnidadAnimacionIlustrada ilustracion = pose != null && pose.targetImage != null
            ? pose.targetImage.GetComponent<UnidadAnimacionIlustrada>() : null;
        // El acercamiento melee ya desplaza a la Duelista. La estocada animada
        // se resuelve en el sitio, sin la pasada adicional de los sprites antiguos.
        if (omitirAnimacionDeUso || casilla == null || ilustracion == null || ilustracion.UsaSecuenciaDuelista
            || ilustracion.PosePasadaEstocada == null || scEstaUnidad.estado_inmovil > 0)
        {
            await base.EsperarPreImpactoAsync(objetivos, casillaOrigenTrampas);
            return;
        }

        Casilla fondo = casilla;
        foreach (Casilla candidata in casilla.ObtenerCasillasenMismaFila())
        {
            if (candidata.posX < fondo.posX) fondo = candidata;
        }

        await BattleManager.DelayCombateAsync(65);
        posePasada = pose;
        ilustracionPasada = ilustracion;
        posePasada.EnterSkillPoseHold(ilustracion.PosePasadaEstocada);
        ilustracion.AvanceDuelista("Estocada", .18f);
        origenPunta = ilustracion.PuntaPasadaEstocada(true);
        Vector3 origen = VfxKit.Pies(scEstaUnidad);
        Vector3 destino = fondo.transform.position;
        direccionPasada = new Vector3(destino.x - origen.x, destino.y - origen.y, 0f).normalized;
        if (direccionPasada == Vector3.zero) direccionPasada = Vector3.right * VfxKit.Frente(scEstaUnidad);

        Vector3 centroBlanco = VfxKit.Pecho(blanco, 0.55f);
        contactoPasada = direccionPasada * Mathf.Max(0f, Vector3.Dot(centroBlanco - origenPunta, direccionPasada));
        destino.z = origen.z;
        fondoPasada = destino - origen + direccionPasada * (VfxKit.Cas * 0.28f);
        estelaPasada = DuelistaVfx.IniciarCorteFila(origenPunta, 0.6f);
        DuelistaVfx.ArranqueCargaDeEstoque(scEstaUnidad, 0.45f);
        await AnimarPasadaAsync(Vector3.zero, contactoPasada, DuracionPasada(contactoPasada.magnitude), true);
    }

    protected override async Task EsperarPostImpactoAsync(List<object> objetivos, Casilla casillaOrigenTrampas)
    {
        if (ilustracionPasada == null)
        {
            await base.EsperarPostImpactoAsync(objetivos, casillaOrigenTrampas);
            return;
        }

        await AnimarPasadaAsync(contactoPasada, fondoPasada, DuracionPasada((fondoPasada - contactoPasada).magnitude), true);
        if (estelaPasada != null) Destroy(estelaPasada.gameObject);
        estelaPasada = null;
        await BattleManager.DelayCombateAsync(80);
        if (posePasada != null && posePasada.poseMover != null && PuedeAnimarPasada())
            posePasada.EnterSkillPoseHold(posePasada.poseMover);
        await AnimarPasadaAsync(fondoPasada, Vector3.zero, 0.29f, false);
        TerminarPasada();
    }

    private static float DuracionPasada(float distancia)
    {
        return Mathf.Clamp(distancia / Mathf.Max(0.01f, VfxKit.Cas * 17f), 0.035f, 0.24f);
    }

    private bool PuedeAnimarPasada()
    {
        return ilustracionPasada != null && scEstaUnidad != null && scEstaUnidad.isActiveAndEnabled
            && scEstaUnidad.HP_actual > 0f && scEstaUnidad.estado_congelado <= 0 && scEstaUnidad.estado_aturdido <= 0;
    }

    private async Task AnimarPasadaAsync(Vector3 desde, Vector3 hasta, float duracion, bool ida)
    {
        float tiempo = 0f;
        while (tiempo < duracion && PuedeAnimarPasada())
        {
            if (BattleManager.Instance == null || !BattleManager.Instance.PausaCombateActiva)
            {
                tiempo += Time.deltaTime;
                float t = Mathf.Clamp01(tiempo / duracion);
                float progreso = !ida ? Mathf.Lerp(.51f, 1f, t) :
                    (hasta == contactoPasada ? Mathf.Lerp(.18f, .36f, t) : Mathf.Lerp(.36f, .51f, t));
                ilustracionPasada.AvanceDuelista("Estocada", progreso);
                ilustracionPasada.DesplazarPose(Vector3.Lerp(desde, hasta, ida ? t : Mathf.SmoothStep(0f, 1f, t)));
                if (ida && estelaPasada != null)
                {
                    Vector3 punta = ilustracionPasada.PuntaPasadaEstocada();
                    float largo = Mathf.Clamp(Vector3.Dot(punta - origenPunta, direccionPasada), 0f, VfxKit.Cas * 0.85f);
                    estelaPasada.Seguir(punta - direccionPasada * largo, punta);
                }
            }
            await Task.Yield();
        }
    }

    private void TerminarPasada()
    {
        if (estelaPasada != null) Destroy(estelaPasada.gameObject);
        if (ilustracionPasada != null) ilustracionPasada.DesplazarPose(Vector3.zero);
        if (posePasada != null)
            posePasada.ExitPoseHold(scEstaUnidad != null && scEstaUnidad.HP_actual > 0f);
        estelaPasada = null;
        ilustracionPasada = null;
        posePasada = null;
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada)
    {
        if (obj is Unidad)
        {
            Unidad objetivo = (Unidad)obj;
            EjecutarAtaqueEstocada(objetivo, tirada, bonusAtaque, 0, true);
        }
        else if (obj is Obstaculo)
        {
            int atributoMixto = ObtenerAtributoMixtoActual();
            Obstaculo objetivo = (Obstaculo)obj;
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + atributoMixto;
            danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje);

            objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
        }
    }

    public void EjecutarRiposteContra(Unidad objetivo, int tirada, int bonusAtaqueAdicional, int bonusDanioPlano)
    {
        ReiniciarResistenciaMagica();
        if (ResisteMagia(objetivo)) { return; } // Resistencia Magica (solo si origenMagico)

        // Contraataque: sesion de ataque marcada como tal (armas procedurales).
        bool sesionContraataque = scEstaUnidad != null && scEstaUnidad.modsArma != null && scEstaUnidad.modsArma.IniciarAtaque(true, false, true);
        try
        {
            EjecutarAtaqueEstocada(objetivo, tirada, bonusAtaque + bonusAtaqueAdicional, bonusDanioPlano, false);
        }
        finally
        {
            if (sesionContraataque && scEstaUnidad.modsArma != null) { scEstaUnidad.modsArma.FinalizarAtaque(); }
        }
    }

    void VFXAplicar(GameObject objetivo, bool critico = false, bool respuesta = false)
    {
        if (respuesta && objetivo != null)
        {
            DuelistaVfx.Respuesta(objetivo.GetComponent<Unidad>(), critico);
            return;
        }
        var motor = SecuenciaDuelista.Motor(scEstaUnidad);
        if (motor != null && motor.UsaSecuenciaDuelista && objetivo != null && objetivo.TryGetComponent(out Unidad blanco))
        {
            DuelistaVfx.ContactoEstocada(VfxKit.Pecho(blanco, .55f), critico);
            return;
        }
        if (PuedeAnimarPasada())
        {
            DuelistaVfx.ContactoEstocada(ilustracionPasada.PuntaPasadaEstocada(), critico);
            return;
        }
        VFXenObjetivo = Resources.Load<GameObject>("VFX/VFX_Estocada");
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

    private void ObtenerObjetivos()
    {
        lObjetivosPosibles.Clear();
        lObstaculosPosibles.Clear();

        int rangoPlus = 0;

        if (esMelee)
        {
            if (Usuario.GetComponent<Unidad>().CasillaPosicion.posX == 3)
            {
                rangoPlus = AumentarRangoMelee();
            }

            if (TieneObstaculooUnidadAdelanteDeSuLado() != 0)
            {
                rangoPlus++;
            }
        }

        List<Casilla> lCasillasafectadas = Origen.ObtenerCasillasRango(1 + rangoPlus, 1);

        foreach (Casilla c in lCasillasafectadas)
        {
            c.ActivarCapaColorRojo();
            if (esMelee && c.transform.GetChild(2).gameObject.activeInHierarchy)
            {
                c.DesactivarCapaColorRojo();
            }

            if (c.Presente == null)
            {
                continue;
            }

            if (c.Presente.GetComponent<Unidad>() == null && c.Presente.GetComponent<Obstaculo>() == null)
            {
                continue;
            }

            if (c.Presente.GetComponent<Unidad>() != null)
            {
                lObjetivosPosibles.Add(c.Presente.GetComponent<Unidad>());
            }

            if (c.Presente.GetComponent<Obstaculo>() != null)
            {
                lObstaculosPosibles.Add(c.Presente.GetComponent<Obstaculo>());
            }
        }

        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva.Clear();
        BattleManager.Instance.lUnidadesPosiblesHabilidadActiva = new List<Unidad>(lObjetivosPosibles);

        BattleManager.Instance.lObstaculosPosiblesHabilidadActiva.Clear();
        BattleManager.Instance.lObstaculosPosiblesHabilidadActiva = new List<Obstaculo>(lObstaculosPosibles);
    }

    private int AumentarRangoMelee()
    {
        int posYorigen = scEstaUnidad.CasillaPosicion.posY;

        List<Casilla> casillasAdyacentesyFrenteColumna1 = new List<Casilla>();
        List<Casilla> casillasAdyacentesyFrenteColumna2 = new List<Casilla>();

        foreach (Transform child in Origen.ladoOpuesto.transform)
        {
            Casilla cas = child.GetComponent<Casilla>();

            if (cas.posX == 3)
            {
                int calculo = Math.Abs(cas.posY - posYorigen);
                if (calculo < 2)
                {
                    casillasAdyacentesyFrenteColumna1.Add(cas);
                }
            }

            if (cas.posX == 2)
            {
                int calculo = Math.Abs(cas.posY - posYorigen);
                if (calculo < 2)
                {
                    casillasAdyacentesyFrenteColumna2.Add(cas);
                }
            }
        }

        foreach (Casilla cas in casillasAdyacentesyFrenteColumna1)
        {
            if (cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad))
            {
                return 0;
            }
        }
        foreach (Casilla casOsc in casillasAdyacentesyFrenteColumna1)
        {
            casOsc.ActivarCapaColorNegro();
        }

        foreach (Casilla cas in casillasAdyacentesyFrenteColumna2)
        {
            if (cas.BloqueaAvanceMeleeDesdeFila(posYorigen, scEstaUnidad))
            {
                return 1;
            }
        }
        foreach (Casilla casOsc in casillasAdyacentesyFrenteColumna2)
        {
            casOsc.ActivarCapaColorNegro();
        }

        return 2;
    }

    private void EjecutarAtaqueEstocada(Unidad objetivo, int tirada, int bonusAtaqueTotal, int bonusDanioPlano, bool gastarAPPorPifia)
    {
        if (objetivo == null)
        {
            return;
        }

        ClaseDuelista duelista = scEstaUnidad as ClaseDuelista;
        int bonusDanioPorcentajeDanza = duelista != null ? duelista.ObtenerBonusDanioPorcentajeDanzaDelEstoque(objetivo) : 0;
        int atributoMixto = ObtenerAtributoMixtoActual();
        float defensaObjetivo = objetivo.ObtenerdefensaActual();
        float criticoRango = scEstaUnidad.mod_CriticoRangoDado + criticoRangoHab;
        int resultadoTirada = TiradaAtaque(tirada, defensaObjetivo, atributoMixto, bonusAtaqueTotal, criticoRango, objetivo, 0);
        AudioDuelista.Impacto(gastarAPPorPifia ? "Toque" : "Respuesta", resultadoTirada);

        if (resultadoTirada == -1)
        {
            print("Pifia");
            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
            if (gastarAPPorPifia)
            {
                scEstaUnidad.EstablecerAPActualA(0);
            }
        }
        else if (resultadoTirada == 0)
        {
            print("Fallo");
            objetivo.FalloAtaqueRecibido(scEstaUnidad, esMelee);
        }
        else if (resultadoTirada == 1)
        {
            print("Roce");
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + atributoMixto + bonusDanioPlano;
            danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje + bonusDanioPorcentajeDanza);
            danio -= danio / 2;

            objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
            VFXAplicar(objetivo.gameObject, false, !gastarAPPorPifia);
        }
        else if (resultadoTirada == 2)
        {
            print("Golpe");
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + atributoMixto + bonusDanioPlano;
            danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje + bonusDanioPorcentajeDanza);

            objetivo.RecibirDanio(danio, tipoDanio, false, scEstaUnidad);
            VFXAplicar(objetivo.gameObject, false, !gastarAPPorPifia);
        }
        else if (resultadoTirada == 3)
        {
            print("Crítico");
            float danio = TiradaDeDados.TirarDanio(scEstaUnidad, XdDanio, daniodX) + atributoMixto + bonusDanioPlano;
            danio = danio / 100 * (100 + scEstaUnidad.mod_DanioPorcentaje + bonusDanioPorcentajeDanza);

            objetivo.RecibirDanio(danio, tipoDanio, true, scEstaUnidad);
            VFXAplicar(objetivo.gameObject, true, !gastarAPPorPifia);
        }

        objetivo.AplicarDebuffPorAtaquesreiterados(1);
    }

    int TieneObstaculooUnidadAdelanteDeSuLado()
    {
        int orX = Origen.posX;
        int orY = Origen.posY;
        GameObject lado = Origen.ladoGO;

        if (orX != 2)
        {
            return 0;
        }

        Casilla casillaRevisar = null;
        foreach (Transform child in lado.transform)
        {
            Casilla cas = child.GetComponent<Casilla>();
            if ((cas.posY == orY) && (cas.posX == orX + 1))
            {
                casillaRevisar = cas;
            }
        }

        if (casillaRevisar != null && casillaRevisar.Presente != null)
        {
            if (casillaRevisar.Presente.GetComponent<Unidad>() != null)
            {
                return 1;
            }

            if (casillaRevisar.Presente.GetComponent<Obstaculo>() != null)
            {
                if (casillaRevisar.Presente.GetComponent<Obstaculo>().bPermiteAtacarDetras)
                {
                    return 2;
                }
                return 0;
            }
        }
        return 0;
    }

    private int ObtenerAtributoMixtoActual()
    {
        return ObtenerAtributoMixto(scEstaUnidad.mod_CarFuerza, scEstaUnidad.mod_CarAgilidad);
    }

    private int ObtenerAtributoMixto(float fuerza, float agilidad)
    {
        return Mathf.CeilToInt((fuerza + agilidad) / 2f);
    }
}
