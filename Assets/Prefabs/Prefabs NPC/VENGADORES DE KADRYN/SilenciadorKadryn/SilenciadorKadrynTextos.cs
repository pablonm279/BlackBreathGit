internal static class SilenciadorKadrynTextos
{
    internal static string Traducir(string clave, int idioma)
    {
        if (idioma == TRADU.IdiomaEspanol) return null;
        return clave switch
        {
            "Silenciador de Kadryn" => T(idioma, "Kadryn Silencer", "Silenciador de Kadryn", "卡德林噤声者"),
            "Espada del Silenciador" => T(idioma, "Silencer's Sword", "Espada do Silenciador", "噤声之剑"),
            "Juramento de Silencio" => T(idioma, "Oath of Silence", "Juramento do Silêncio", "寂静誓言"),
            "Retirada velada" => T(idioma, "Veiled Retreat", "Retirada Velada", "隐幕撤离"),
            "Acecho del Silenciador" => T(idioma, "Silencer's Ambush", "Espreita do Silenciador", "噤声伏击"),
            _ => null
        };
    }
    static string T(int idioma, string en, string pt, string zh) =>
        idioma == TRADU.IdiomaPortugues ? pt : idioma == TRADU.IdiomaChinoSimplificado ? zh : en;
}
