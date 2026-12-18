internal static class HadaCenizaTextos
{
   internal const string Nombre = "Hada de Ceniza";
   internal const string Golpe = "Golpe feérico";
   internal const string Burla = "Burla feérica";
   internal const string Don = "Don de ceniza";
   internal const string Descripcion = "Entre ceniza y hojas quemadas se oye su risa. Un golpe suyo trae Mala Suerte; quien la derrota se queda con la Buena.";

   internal static string Traducir(string texto, int idioma)
   {
      if (idioma == TRADU.IdiomaEspanol) return null;
      return texto switch
      {
         Nombre => Localizar(idioma, "Ash Fairy", "Fada de Cinzas", "灰烬仙灵"),
         Golpe => Localizar(idioma, "Fae Strike", "Golpe Feérico", "仙灵打击"),
         Burla => Localizar(idioma, "Fae Taunt", "Provocação Feérica", "仙灵挑衅"),
         Don => Localizar(idioma, "Ashen Gift", "Dádiva de Cinzas", "灰烬馈赠"),
         Descripcion => Localizar(idioma, "It laughs among ashes and burnt leaves. Its strike brings Bad Luck; whoever defeats it inherits the Good.",
           "Sua risada ecoa entre cinzas e folhas queimadas. Seu golpe traz Má Sorte; quem a derrota fica com a Boa.",
           "笑声穿过灰烬与焦叶。仙灵一击带来厄运，而击败它的人将得到好运。"),
         _ => null
      };
   }

   static string Localizar(int idioma, string en, string pt, string zh) =>
      idioma == TRADU.IdiomaPortugues ? pt : idioma == TRADU.IdiomaChinoSimplificado ? zh : en;
}