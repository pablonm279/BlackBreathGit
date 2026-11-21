using UnityEngine;

public class REPRESENTACIONPasoLigero : Habilidad
{
    public bool seusoEsteTurno = false;

    public override void Awake()
    {
        nombre = "Paso Ligero";
        IDenClase = 0;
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

        imHab = Resources.Load<Sprite>("imHab/Duelista_PasoLigero");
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
        string colorTitulo = "#5dade2";
        string colorEncabezado = "#44d3ec";

        bool esChino = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
        string titulo = esIngles ? "Light Step" : esChino ? "轻盈步伐" : esPortugues ? "Passo Leve" : "Paso Ligero";
        string subtitulo = esIngles
            ? "Discount one diagonal move or ally swap each turn."
            : esChino
                ? "每回合减免一次对角移动或与友军互换位置的消耗。"
                : esPortugues
                    ? "Reduz o custo de um movimento diagonal ou troca por turno."
                    : "Reduce el costo de un movimiento diagonal o intercambio por turno.";

        {
            bool esChinoG = TRADU.i != null && TRADU.i.nIdioma == TRADU.IdiomaChinoSimplificado;
            string L(string es, string en, string pt, string zh) => esIngles ? en : esChinoG ? zh : esPortugues ? pt : es;
            string ap = TerminoDescripcion(TerminoDescripcionId.PuntosAccion, L("AP", "AP", "AP", "行动点"), "ap");
            txtDescripcion = ConstruirDescripcionGrilla(
                titulo,
                L("Pasiva: reduce el costo de un movimiento ágil por turno.", "Passive: Reduces the cost of one agile movement each turn.", "Passiva: reduz o custo de um movimento ágil por turno.", "被动：每回合减少一次敏捷移动的消耗。"),
                new System.Collections.Generic.List<LineaDescripcionNormalizada>
                {
                    FilaGrilla(EtiquetaGrilla.Activacion, L("Se mueve en diagonal o intercambia posiciones con un aliado.", "Moves diagonally or swaps positions with an ally.", "Move-se diagonalmente ou troca de posição com um aliado.", "斜向移动，或与友军互换位置。")),
                    FilaGrilla(EtiquetaGrilla.Efecto, L($"El movimiento cuesta 1 {ap} menos.", $"Movement costs 1 less {ap}.", $"O movimento custa 1 {ap} a menos.", $"该次移动消耗的{ap} -1。")),
                    FilaGrilla(EtiquetaGrilla.Limite, L("Una vez por turno.", "Once per turn.", "Uma vez por turno.", "每回合一次。"))
                });
            return;
        }

        string cuerpo = "";
        if (esIngles)
        {
            cuerpo += $"<color={colorEncabezado}><b>Type:</b></color> Passive\n";
            cuerpo += $"<color={colorEncabezado}><b>Uses:</b></color> once per turn\n";
            cuerpo += $"<color={colorEncabezado}><b>Effect:</b></color> diagonal movement or swapping position with an ally costs -1 AP";
        }
        else if (esPortugues)
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Passiva\n";
            cuerpo += $"<color={colorEncabezado}><b>Usos:</b></color> uma vez por turno\n";
            cuerpo += $"<color={colorEncabezado}><b>Efeito:</b></color> mover-se na diagonal ou trocar posicao com um aliado custa -1 AP";
        }
        else
        {
            cuerpo += $"<color={colorEncabezado}><b>Tipo:</b></color> Pasiva\n";
            cuerpo += $"<color={colorEncabezado}><b>Usos:</b></color> una vez por turno\n";
            cuerpo += $"<color={colorEncabezado}><b>Efecto:</b></color> moverse en diagonal o intercambiar posicion con un aliado cuesta -1 AP";
        }

        txtDescripcion = $"<size=115%><color={colorTitulo}><b>{titulo}</b></color></size>\n\n";
        txtDescripcion += $"<color=#8f8f8f><i>{subtitulo}</i></color>\n\n";
        txtDescripcion += "<color=#3f4744><size=85%>--------------------------------</size></color>\n\n";
        txtDescripcion += cuerpo;
    }

    public override void AplicarEfectosHabilidad(object obj, int tirada, Casilla nada) { }

    public override void Activar() { }
}
