using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class UIValentiaBatalla : MonoBehaviour
{
    private const float DuracionPulso = 0.55f;
    private static readonly Color BronceEnReposo = new Color(0.86f, 0.86f, 0.86f);
    private static readonly Vector2[] PosicionesMotas =
    {
        new Vector2(0.15f, 0.69f), new Vector2(0.81f, 0.78f), new Vector2(0.74f, 0.27f)
    };

    private readonly Image[] motas = new Image[PosicionesMotas.Length];
    private Image imagen;
    private UIEstadoCuadro cuadro;
    private Unidad unidad;
    private Canvas canvas;
    private int valorMostrado;
    private bool valorInicializado;
    private bool pulsoActivo;
    private float inicioPulso = float.NegativeInfinity;

    internal static string Etiqueta => BitacoraTextos.T("Valentía", "Bravery", "Valentia", "勇气");

    internal void Configurar(Image imagen, Unidad unidad, bool enBarra)
    {
        this.imagen = imagen;
        this.unidad = unidad;
        canvas = imagen.GetComponentInParent<Canvas>(true);
        // La barra ya compensa la escala desigual de sus ejes. Ajustar otra vez al aspecto del sprite lo estrecha.
        imagen.preserveAspect = !enBarra;
        imagen.raycastTarget = false;
        imagen.color = BronceEnReposo;
        cuadro = imagen.gameObject.AddComponent<UIEstadoCuadro>();
        cuadro.debarravida = enBarra;
        if (!enBarra)
            cuadro.ConfigurarParaFicha(null, false);
        cuadro.ConfigurarTooltipDinamico(Detalle);
    }

    internal void Mostrar(int valor, float inicio)
    {
        if (!valorInicializado || valorMostrado != valor)
        {
            valorMostrado = valor;
            valorInicializado = true;
            imagen.sprite = ArteInfoBatalla.Sprite("valentia-" + Rango(valor));
            cuadro.RefrescarTooltipVisible();
        }

        if (inicioPulso != inicio)
        {
            inicioPulso = inicio;
            pulsoActivo = true;
            ActualizarPulso();
        }
    }

    internal void MostrarEnBarra()
    {
        int valor = Mathf.RoundToInt(unidad.ValentiaP_actual);
        Mostrar(valor, valorInicializado && valor != valorMostrado ? Time.unscaledTime : inicioPulso);
    }

    internal void ActivarTooltip() => cuadro.ActivarTooltip();
    internal void DesactivarTooltip() => cuadro.DesactivarTooltip();

    internal bool ContienePuntero()
    {
        return isActiveAndEnabled
            && cuadro.RectHoverPantalla(UIEstadoCuadro.CamaraHover(canvas), out Rect zona, out _)
            && zona.Contains(EntradaPuntero.Posicion);
    }

    private void Update()
    {
        if (pulsoActivo)
            ActualizarPulso();
    }

    private void ActualizarPulso()
    {
        float avance = Mathf.Clamp01((Time.unscaledTime - inicioPulso) / DuracionPulso);
        imagen.color = Color.Lerp(BronceEnReposo, Color.white, (1f - avance) * (1f - avance));

        for (int i = 0; i < motas.Length; i++)
        {
            float tramo = Mathf.Clamp01((avance - i * 0.08f) / 0.73f);
            float alpha = Mathf.Sin(tramo * Mathf.PI) * (0.52f - i * 0.08f);
            if (alpha > 0.003f && motas[i] == null)
                motas[i] = CrearMota(i);
            if (motas[i] != null)
            {
                motas[i].enabled = alpha > 0.003f;
                motas[i].color = new Color(1f, 0.85f, 0.56f, alpha);
            }
        }

        if (avance >= 1f)
            pulsoActivo = false;
    }

    private Image CrearMota(int indice)
    {
        var objeto = new GameObject("Mota de Valentía", typeof(RectTransform), typeof(Image));
        objeto.layer = gameObject.layer;
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(transform, false);
        float mitad = 0.035f - indice * 0.004f;
        rect.anchorMin = PosicionesMotas[indice] - Vector2.one * mitad;
        rect.anchorMax = PosicionesMotas[indice] + Vector2.one * mitad;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var mota = objeto.GetComponent<Image>();
        mota.raycastTarget = false;
        return mota;
    }

    private static int Rango(int valor) => valor switch
    {
        <= -5 => 0,
        <= -3 => 1,
        >= 5 => 4,
        >= 3 => 3,
        _ => 2
    };

    private string Detalle()
    {
        int valor = Mathf.RoundToInt(unidad.ValentiaP_actual);
        string clave = Rango(valor) switch
        {
            0 => "Desesperanzado",
            1 => "Desmotivado",
            3 => "Motivado",
            4 => "Euforia",
            _ => null
        };
        string estado = clave == null
            ? BitacoraTextos.T("Neutral", "Neutral", "Neutro", "中立")
            : (TRADU.i != null ? TRADU.i.Traducir(clave) : clave);

        var modificadores = new List<string>();
        if (clave != null)
        {
            foreach (Buff buff in unidad.GetComponents<Buff>())
            {
                if (buff == null || buff.RemocionAplicada
                    || buff.buffNombre is not ("Motivado" or "Euforia" or "Desmotivado" or "Desesperanzado"))
                    continue;

                AgregarModificador(modificadores, BitacoraTextos.Mental, buff.cantTsMental);
                AgregarModificador(modificadores, BitacoraTextos.Fortaleza, buff.cantTsFortaleza);
                AgregarModificador(modificadores, BitacoraTextos.Reflejos, buff.cantTsReflejos);
                AgregarModificador(modificadores, BitacoraTextos.T("Fuerza", "Strength", "Força", "力量"), buff.cantAtFue);
                AgregarModificador(modificadores, BitacoraTextos.T("Agilidad", "Agility", "Agilidade", "敏捷"), buff.cantAtAgi);
                AgregarModificador(modificadores, BitacoraTextos.T("Poder", "Power", "Poder", "威能"), buff.cantAtPod);
            }
        }
        if (modificadores.Count == 0)
            modificadores.Add(BitacoraTextos.T("Sin modificadores activos", "No active modifiers",
                "Sem modificadores ativos", "无生效的修正"));

        return $"<b>{Etiqueta} {valor:+0;-0;0} · {estado}</b>\n{string.Join("\n", modificadores)}";
    }

    private static void AgregarModificador(List<string> lista, string etiqueta, float cantidad)
    {
        if (cantidad == 0f)
            return;
        string color = cantidad > 0f ? "#83d589" : "#f47c72";
        lista.Add($"{etiqueta} <color={color}>{cantidad:+0.##;-0.##}</color>");
    }
}
