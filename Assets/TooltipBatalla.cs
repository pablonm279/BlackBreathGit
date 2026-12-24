using System.Collections;
using UnityEngine;
using TMPro;

public class TooltipBatalla : MonoBehaviour
{
    public static TooltipBatalla Instance;
    public static TooltipBatalla InstanceCostoMovimiento;

    public GameObject tooltipObject;
    public TextMeshProUGUI tooltipText;
    public bool usoSoloCostoMov;
    private FichaTooltip ficha;
    private AyudaTerreno terreno;
    private Casilla casillaVisible;
    private Unidad unidadVisible;
    private int ultimoHover, ultimoCoste;
    private float proximaLectura;
    private string ultimoAviso;
    private Component origen;

    private TooltipEstadoBatalla estadoCompacto;
    private Coroutine ocultarTooltipEstadoCoroutine;

    private const float DemoraOcultarTooltipEstado = 0.08f;

    public bool tooltipFade = false;
    void Awake()
    {
        RegistrarInstancia();
        if (tooltipObject == null) { return; }

        ficha = FichaTooltip.Crear(tooltipObject, 365, out tooltipText);
        if (usoSoloCostoMov) terreno = new AyudaTerreno();
    }

    private void RegistrarInstancia()
    {
        if (usoSoloCostoMov)
        {
            InstanceCostoMovimiento = this;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (InstanceCostoMovimiento == this)
        {
            InstanceCostoMovimiento = null;
        }
    }

    public void ShowTooltip(int tipo) => MostrarDescripcion(tipo, null);

    internal void MostrarDescripcion(int tipo, Component fuente)
    {
        if (!PrepararMostrarTooltip(fuente)) return;
        string texto = ObtenerContenidoTooltip(tipo);
        if (TRADU.i != null && tipo > 13 && tipo != 36) texto = TRADU.i.Traducir(texto);
        ficha.MostrarTexto(texto, EntradaPuntero.Posicion, separarNombre: true);
        if (tooltipFade) Invoke(nameof(HideTooltip), 3f);
    }

    internal TooltipEstadoBatalla MostrarEstado(UIEstadoCuadro cuadro, string texto)
    {
        // tooltipObject es este mismo GameObject y se desactiva al ocultar el tooltip general;
        // el tooltip de estado vive en el canvas raiz, asi que no depende de que este activo.
        if (usoSoloCostoMov || tooltipObject == null)
            return null;

        HideTooltipSinAnim();
        estadoCompacto = TooltipEstadoBatalla.Mostrar(tooltipObject.GetComponentInParent<Canvas>(true), cuadro, texto);
        return estadoCompacto;
    }

    public void ShowTooltipText(string txt) => ShowTooltipTextSinAnim(txt);

    public void SolicitarOcultarTooltipEstado()
    {
        if (usoSoloCostoMov || tooltipObject == null) { return; }

        CancelarOcultadoTooltipEstado();
        if (!isActiveAndEnabled)
        {
            HideTooltipSinAnim();
            return;
        }

        ocultarTooltipEstadoCoroutine = StartCoroutine(OcultarTooltipEstadoConDemora());
    }

    private IEnumerator OcultarTooltipEstadoConDemora()
    {
        yield return new WaitForSecondsRealtime(DemoraOcultarTooltipEstado);
        ocultarTooltipEstadoCoroutine = null;
        HideTooltipSinAnim();
    }

    private bool PrepararMostrarTooltip(Component fuente)
    {
        if (usoSoloCostoMov || ficha == null || UIEstadoCuadro.HayIconoBarraVidaBajoPuntero) return false;
        CancelInvoke(nameof(HideTooltip));
        CancelarOcultadoTooltipEstado();
        OcultarEstadoCompacto();
        InstanceCostoMovimiento?.HideTooltipSinAnim();
        origen = fuente;
        return true;
    }

    internal void OcultarDe(Component fuente)
    {
        if (origen == fuente) HideTooltipSinAnim();
    }

    private void CancelarOcultadoTooltipEstado()
    {
        if (ocultarTooltipEstadoCoroutine == null) { return; }

        StopCoroutine(ocultarTooltipEstadoCoroutine);
        ocultarTooltipEstadoCoroutine = null;
    }

    public void ShowTooltipTextSinAnim(string txt)
    {
        ShowTooltipTextSinAnimDirecto(TRADU.i != null ? TRADU.i.Traducir(txt) : txt);
    }

    public void ShowTooltipTextSinAnimDirecto(string txt)
    {
        if (PrepararMostrarTooltip(null)) ficha.MostrarTexto(txt, EntradaPuntero.Posicion);
    }

    internal void MostrarConsumible(Component fuente, string nombre, string efectos)
    {
        if (PrepararMostrarTooltip(fuente))
            ficha.Mostrar(nombre, efectos, null, FichaTooltip.Tono.Normal, EntradaPuntero.Posicion);
    }

    public void ShowTooltipCostoMovimiento(string txt)
    {
        if (!usoSoloCostoMov || ficha == null || UIEstadoCuadro.HayIconoBarraVidaBajoPuntero) return;
        casillaVisible = null;
        ficha.MostrarTexto(txt, EntradaPuntero.Posicion);
    }

    internal void MostrarCasilla(Casilla casilla, int coste, string aviso)
    {
        if (terreno == null || BattleManager.Instance == null) return;
        if (UIEstadoCuadro.HayIconoBarraVidaBajoPuntero
            || (Instance != null && Instance.tooltipObject != null && Instance.tooltipObject.activeInHierarchy)
            || (TutorialTooltipManager.Instance != null && TutorialTooltipManager.Instance.EstaMostrandoTooltip)
            || BattleManager.Instance.EntradaBatallaBloqueadaPorUI
            || BattleManager.Instance.SeleccionandoObjetivo
            || BattleManager.Instance.EstaPunteroSobreUIExterna(soloPantalla: true))
        {
            OcultarCasilla(casilla);
            return;
        }

        // El puntero sigue cada frame. Los contadores de una misma casilla no requieren
        // reconstruir los textos ni medir TMP en cada OnMouseOver.
        ultimoHover = Time.frameCount;
        Unidad unidad = BattleManager.Instance.unidadActiva;
        if (casillaVisible == casilla && unidadVisible == unidad && coste == ultimoCoste
            && aviso == ultimoAviso && Time.unscaledTime < proximaLectura) return;
        casillaVisible = casilla;
        unidadVisible = unidad;
        ultimoCoste = coste;
        ultimoAviso = aviso;
        proximaLectura = Time.unscaledTime + .15f;
        terreno.Mostrar(ficha, casilla, unidad, coste, aviso);
    }

    internal void OcultarCasilla(Casilla casilla)
    {
        if (casillaVisible == casilla) HideTooltipSinAnim();
    }

    private string ObtenerContenidoTooltip(int tipo)
    {
        switch (tipo)
        {
            case 1:
                return BitacoraTextos.T("Defensa: Reduce la probabilidad de que te acierten.", "Defense: Reduces the chance of being hit.",
                    "Defesa: Reduz a chance de sofrer um acerto.", "防御：降低被命中的概率。");
            case 2:
                return BitacoraTextos.T("Armadura: Cada punto reduce en 1 el daño físico recibido.", "Armor: Each point reduces physical damage taken by 1.",
                    "Armadura: Cada ponto reduz em 1 o dano físico recebido.", "护甲：每点使受到的物理伤害降低1点。");
            case 3:
                return BitacoraTextos.T("Reflejos: Ayudan a evitar efectos como las quemaduras de las llamas.", "Reflex: Helps avoid effects such as burning from flames.",
                    "Reflexos: Ajudam a evitar efeitos como queimaduras das chamas.", "反射：有助于避免火焰引起的燃烧等效果。");
            case 4:
                return BitacoraTextos.T("Fortaleza: Mejora tus tiradas de salvación contra efectos físicos.", "Fortitude: Improves saving throws against physical effects.",
                    "Fortitude: Melhora os testes de resistência contra efeitos físicos.", "强韧：提高对抗身体异常效果的豁免检定。");
            case 5:
                return BitacoraTextos.T("Mental: Mejora tus tiradas de salvación contra efectos mentales.", "Mental: Improves saving throws against mental effects.",
                    "Mental: Melhora os testes de resistência contra efeitos mentais.", "心智：提高对抗精神效果的豁免检定。");
            case 6:
                return BitacoraTextos.T("Valentía: Representa la moral en combate.", "Valour: Represents morale in battle.",
                    "Valentia: Representa a moral em combate.", "勇气：代表战斗中的士气。");
            case 7:
                return BitacoraTextos.T("Resistencia al Fuego: reduce el daño de Fuego recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Fire Resistance: reduces Fire damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência ao Fogo: reduz o dano de Fogo recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "火焰抗性：每点使受到的火焰伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 8:
                return BitacoraTextos.T("Resistencia al Frío: reduce el daño de Frío recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Cold Resistance: reduces Cold damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência ao Frio: reduz o dano de Frio recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "冰霜抗性：每点使受到的冰霜伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 9:
                return BitacoraTextos.T("Resistencia al Rayo: reduce el daño de Rayo recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Lightning Resistance: reduces Lightning damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência ao Raio: reduz o dano de Raio recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "闪电抗性：每点使受到的闪电伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 10:
                return BitacoraTextos.T("Resistencia al Ácido: reduce el daño de Ácido recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Acid Resistance: reduces Acid damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência ao Ácido: reduz o dano de Ácido recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "酸性抗性：每点使受到的酸性伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 11:
                return BitacoraTextos.T("Resistencia Arcana: reduce el daño de Arcano recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Arcane Resistance: reduces Arcane damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência Arcana: reduz o dano de Arcano recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "奥术抗性：每点使受到的奥术伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 12:
                return BitacoraTextos.T("Resistencia Necrótica: reduce el daño de Necrótico recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Necrotic Resistance: reduces Necrotic damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência Necrótica: reduz o dano de Necrótico recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "死灵抗性：每点使受到的死灵伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 13:
                return BitacoraTextos.T("Resistencia Divina: reduce el daño de Divino recibido un 5% por punto (máx. 75%). En negativo es debilidad: +5% de daño por punto.", "Divine Resistance: reduces Divine damage taken by 5% per point (max 75%). When negative it is a weakness: +5% damage per point.", "Resistência Divina: reduz o dano de Divino recebido em 5% por ponto (máx. 75%). Se negativa, é fraqueza: +5% de dano por ponto.", "神圣抗性：每点使受到的神圣伤害降低 5%（最多 75%）。为负时为弱点：每点伤害 +5%。");
            case 14:
                return "Residuo Energético: Otorga daño arcano y hiere levemente.";
            case 15:
                return "Zona bajo Vigilancia del Explorador.";
            case 16:
                return "Añade daño fuego al Explorador si está adyacente.";
            case 17:
                return "Abrojos: Inflige daño y puede desangrar.";
            case 18:
                return BitacoraTextos.T("Eco Divino", "Divine Echo", "Eco Divino", "神圣回响") + ": " + AyudaTerreno.DescripcionEco();
            case 19:
                return "Humo: Esconde a los personajes dentro.";
            case 20:
                return "Escudo de Fe: Protege a los aliados dentro.";
            case 21:
                return "Masa Contaminada: Hace daño ácido. Potencia enemigos corruptos.";
            case 22:
                return "Pinchos: Daña a enemigos que los pisen.";
            case 23:
                return "Barricada: Obstáculo para enemigos. Hiere al ser atacada.";
            case 24:
                return "Puesto de Tiro: Aumenta ataque y defensa a aliados dentro.";
            case 25:
                return "Pilar de Luz: Obstáculo que daña a enemigos al ser atacado.";
            case 26:
                return "Trampa Improvisada: Daña y marca a unidades que la pisen.";
            case 27:
                return "Restos de Aliento: Potencia y cura a los Vengadores de Kadryn.";
            case 28:
                return "Primer Golpe: el Alabardero ataca a la primera unidad que entra en la casilla.";
            case 29:
                return "Refuerzos aliados disponibles, irán uniéndose a la batalla gradualmente.";
            case 30:
                return "Refuerzos enemigos disponibles, irán uniéndose a la batalla gradualmente.";
            case 31:
                return "Llamas: infligen daño fuego a unidades que entren en la casilla.";
            case 32:
                return "Barro: reduce 2 PA a unidades que entren en la casilla.";
            case 33:
                return "Modo Rápido";
            case 34:
                return "Mirada de Masacre: al moverse aquí, Tirada de salvación mental CD 13 o se pierde el turno.";
            case 35:
                return "Escape: los personajes podrán escapar desde esta casilla.";
            case 36:
                return BitacoraTextos.T("Esfuerzo: Tomas prestados PA del próximo turno y tu Defensa baja durante un turno.",
                    "Exertion: Borrow AP from your next turn and lose Defense for one turn.",
                    "Esforço: Você usa PA do próximo turno e perde Defesa por um turno.", "奋力：预支下回合的行动点，防御降低1回合。");
            default:
                return "Tooltip desconocido";
        }
    }

    public void HideTooltip() => Ocultar(false);
    public void HideTooltipSinAnim() => Ocultar(true);

    private void Ocultar(bool inmediato)
    {
        CancelInvoke(nameof(HideTooltip));
        CancelarOcultadoTooltipEstado();
        OcultarEstadoCompacto();
        casillaVisible = null;
        origen = null;
        if (ficha != null) ficha.Ocultar(inmediato);
    }

    // El tooltip de un icono de estado solo lo cierra el propio icono al salir el puntero.
    private void OcultarEstadoCompacto()
    {
        if (UIEstadoCuadro.HayIconoBarraVidaBajoPuntero) { return; }
        estadoCompacto?.Ocultar();
    }

    void LateUpdate()
    {
        // También cubre una casilla desactivada, un cambio de modo de entrada o un menú
        // que interrumpe el hover sin enviar OnMouseExit.
        if (usoSoloCostoMov && !ReferenceEquals(casillaVisible, null) && (Time.frameCount - ultimoHover > 1 || casillaVisible == null))
            HideTooltipSinAnim();
    }
}
