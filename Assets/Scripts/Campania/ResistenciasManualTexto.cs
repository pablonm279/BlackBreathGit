// Aclaracion del Manual (tema Combate) para las resistencias elementales en porcentaje (pedido de Pablo, 2026-12-12).
// El parrafo "---Resistencias y Debilidades" esta serializado en la escena (ES/EN/PT) y en zh-Hans.json (ZH):
// al leerlo se reemplaza la frase vieja por la regla nueva (5% por punto, tope 75%, debilidad minimo +1).
public static class ResistenciasManualTexto
{
    private static readonly string[][] Reemplazos =
    {
        new[]
        {
            "que reduce ese daño. Si es negativa, es una Debilidad y lo aumenta.",
            "que reduce ese daño un 5% por punto (máx. 75%) y se muestra en %. Si es negativa, es una Debilidad y lo aumenta un 5% por punto (como mínimo +1 de daño)."
        },
        new[]
        {
            "which reduces that damage. If it's negative, it's a Weakness and increases it.",
            "which reduces that damage by 5% per point (max 75%) and is shown as a %. If it's negative, it's a Weakness and increases it by 5% per point (at least +1 damage)."
        },
        new[]
        {
            "que reduz esse dano. Se for negativa, é uma Fraqueza e o aumenta.",
            "que reduz esse dano em 5% por ponto (máx. 75%) e é mostrada em %. Se for negativa, é uma Fraqueza e o aumenta em 5% por ponto (no mínimo +1 de dano)."
        },
        new[]
        {
            "会减少该类伤害。若抗性为负，就是弱点，会增加该类伤害。",
            "每点使该类伤害减少 5%（最多 75%），以百分比显示。若抗性为负，就是弱点，每点使该类伤害增加 5%（至少 +1）。"
        },
        new[]
        {
            "该抗性会减少（若是弱点则会增加）该类型所受到的伤害。",
            "该抗性每点使该类型所受到的伤害减少 5%（最多 75%）；若是弱点，则每点增加 5%（至少 +1）。"
        },
    };

    public static string Aclarar(string texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return texto;
        }

        for (int i = 0; i < Reemplazos.Length; i++)
        {
            if (texto.Contains(Reemplazos[i][0]))
            {
                texto = texto.Replace(Reemplazos[i][0], Reemplazos[i][1]);
            }
        }

        return texto;
    }
}
