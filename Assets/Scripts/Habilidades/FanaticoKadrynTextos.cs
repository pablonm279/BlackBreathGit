internal static class FanaticoKadrynTextos
{
   internal const string Nombre = "Fanático de Kadryn";
   internal const string Golpe = "Golpe de garrote";
   internal const string Fervor = "Fervor de Kadryn";
   internal const string DescripcionFervor = "Inflige un 20 % más de daño con su garrote a los personajes corrompidos.";

   internal static string Traducir(string clave, int idioma)
   {
      if (idioma == TRADU.IdiomaEspanol) return null;
      return clave switch
      {
         Nombre => Localizar(idioma, "Kadryn Fanatic", "Fanático de Kadryn", "卡德林狂信徒"),
         Golpe => Localizar(idioma, "Club Strike", "Golpe de porrete", "棍击"),
         Fervor => Localizar(idioma, "Kadryn's Zeal", "Fervor de Kadryn", "卡德林的狂热"),
         DescripcionFervor => Localizar(idioma, "Its club deals 20% more damage to corrupted characters.",
            "Seu porrete causa 20% a mais de dano a personagens corrompidos.", "用棍攻击受腐化的角色时，造成的伤害提高20%。"),
         _ => null
      };
   }
   static string Localizar(int idioma, string en, string pt, string zh) =>
      idioma == TRADU.IdiomaPortugues ? pt : idioma == TRADU.IdiomaChinoSimplificado ? zh : en;
}
