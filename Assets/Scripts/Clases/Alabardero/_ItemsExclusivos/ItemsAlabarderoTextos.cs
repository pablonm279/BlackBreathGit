using System.Collections.Generic;

// Nombres y descripciones (4 idiomas) de la linea de items del Alabardero. La clave es el nombre base en
// español que guarda el prefab (sNombreItem), igual que armaEstoque/armaduraCoraza. No usa TRADU.
public static class ItemsAlabarderoTextos
{
  public struct Texto
  {
    public string[] nombre;      // es, en, pt, zh
    public string[] descripcion; // es, en, pt, zh
  }

  static readonly Dictionary<string, Texto> textos = new Dictionary<string, Texto>
  {
    // ---------------- Alabardas
    { "Alabarda", T(
      new[] { "Alabarda", "Halberd", "Alabarda", "长戟" },
      new[] { "Asta larga, punta y hacha: el arma de quien elige dónde se pelea.\n\nHabilidad de ataque: Alabardazo.",
              "Long haft, point and axe: the weapon of whoever chooses where the fight happens.\n\nAttack ability: Halberd Strike.",
              "Haste longa, ponta e machado: a arma de quem escolhe onde se luta.\n\nHabilidade de ataque: Golpe de Alabarda.",
              "长柄、尖刺与斧刃：决定战场位置之人的兵器。\n\n攻击技能：长戟击。" }) },
    { "Alabarda Blasonada", T(
      new[] { "Alabarda Blasonada", "Emblazoned Halberd", "Alabarda Brasonada", "纹章长戟" },
      new[] { "Lleva el escudo familiar pintado en el asta, por si alguien dudaba.\n\nHabilidad de ataque: Alabardazo.",
              "The family crest is painted on the haft, in case anyone had doubts.\n\nAttack ability: Halberd Strike.",
              "Leva o brasão da família pintado na haste, caso alguém duvidasse.\n\nHabilidade de ataque: Golpe de Alabarda.",
              "戟杆上绘着家族纹章，以免有人不知道。\n\n攻击技能：长戟击。" }) },
    { "Alabarda de Gala", T(
      new[] { "Alabarda de Gala", "Parade Halberd", "Alabarda de Gala", "礼仪长戟" },
      new[] { "Pensada para desfiles, afilada para todo lo demás.\n\nHabilidad de ataque: Alabardazo.",
              "Made for parades, sharpened for everything else.\n\nAttack ability: Halberd Strike.",
              "Feita para desfiles, afiada para todo o resto.\n\nHabilidade de ataque: Golpe de Alabarda.",
              "为游行而造，为其他一切而磨。\n\n攻击技能：长戟击。" }) },
    { "Alabarda del Gancho Largo", T(
      new[] { "Alabarda del Gancho Largo", "Long Hook Halberd", "Alabarda do Gancho Longo", "长钩长戟" },
      new[] { "Su gancho trasero abre heridas que no cierran solas.\n\nHabilidad de ataque: Alabardazo.\nEfecto: puede aplicar Sangrado al impactar.",
              "Its back hook opens wounds that won't close on their own.\n\nAttack ability: Halberd Strike.\nEffect: may apply Bleed on hit.",
              "Seu gancho traseiro abre feridas que não fecham sozinhas.\n\nHabilidade de ataque: Golpe de Alabarda.\nEfeito: pode aplicar Sangramento ao acertar.",
              "背钩撕开的伤口难以自行愈合。\n\n攻击技能：长戟击。\n效果：命中时可能造成流血。" }) },
    { "Alabarda del Linaje", T(
      new[] { "Alabarda del Linaje", "Halberd of the Lineage", "Alabarda da Linhagem", "世系长戟" },
      new[] { "Siete generaciones la empuñaron. Todas lo recuerdan en voz alta.\n\nHabilidad de ataque: Alabardazo.",
              "Seven generations wielded it. All of them mention it loudly.\n\nAttack ability: Halberd Strike.",
              "Sete gerações a empunharam. Todas fazem questão de lembrar.\n\nHabilidade de ataque: Golpe de Alabarda.",
              "七代人曾执此戟，个个都爱大声提起。\n\n攻击技能：长戟击。" }) },
    // ---------------- Brigantinas
    { "Brigantina", T(
      new[] { "Brigantina", "Brigandine", "Brigantina", "布面甲" },
      new[] { "Placas remachadas bajo tela fina: protección sin renunciar a la elegancia.",
              "Riveted plates beneath fine cloth: protection without giving up elegance.",
              "Placas rebitadas sob tecido fino: proteção sem abrir mão da elegância.",
              "精致布料下铆着甲片：既有防护，也不失体面。" }) },
    { "Brigantina Remachada", T(
      new[] { "Brigantina Remachada", "Riveted Brigandine", "Brigantina Rebitada", "铆钉布面甲" },
      new[] { "Más remaches de los necesarios. Ninguno sobra.",
              "More rivets than necessary. None of them wasted.",
              "Mais rebites que o necessário. Nenhum sobra.",
              "铆钉比需要的多，却一颗也不多余。" }) },
    { "Brigantina de Terciopelo", T(
      new[] { "Brigantina de Terciopelo", "Velvet Brigandine", "Brigantina de Veludo", "天鹅绒布面甲" },
      new[] { "Terciopelo carmesí sobre acero: nadie duda de quién manda.",
              "Crimson velvet over steel: no one doubts who is in charge.",
              "Veludo carmesim sobre aço: ninguém duvida de quem manda.",
              "钢甲外覆深红天鹅绒：谁说了算，一目了然。" }) },
    { "Brigantina del Cuadro", T(
      new[] { "Brigantina del Cuadro", "Brigandine of the Square", "Brigantina do Quadrado", "方阵布面甲" },
      new[] { "Forjada para sostener la formación cuando todo lo demás cede.",
              "Forged to hold the formation when everything else gives way.",
              "Forjada para sustentar a formação quando todo o resto cede.",
              "为在一切崩溃时守住阵型而锻造。" }) },
    { "Brigantina del Heredero", T(
      new[] { "Brigantina del Heredero", "Heir's Brigandine", "Brigantina do Herdeiro", "继承人布面甲" },
      new[] { "Hecha a medida para el primogénito. Le queda perfecta, como todo.",
              "Tailored for the firstborn. It fits perfectly, like everything else.",
              "Feita sob medida para o primogênito. Cai perfeitamente, como tudo.",
              "为长子量身定制。和他的一切一样，完美合身。" }) },
  };

  static Texto T(string[] nombre, string[] descripcion) => new Texto { nombre = nombre, descripcion = descripcion };

  public static bool Localizar(Item item)
  {
    if (item == null || string.IsNullOrEmpty(item.sNombreItem)) { return false; }
    string clave = item.sNombreItem.Trim();
    if (!textos.TryGetValue(clave, out Texto texto)) { return false; }

    string mejora = item.nivelMejora > 0 ? " +" + item.nivelMejora : string.Empty;
    item.sNombreItem = AlabarderoComun.L(texto.nombre[0], texto.nombre[1], texto.nombre[2], texto.nombre[3]) + mejora;
    item.itemDescripcion = AlabarderoComun.L(texto.descripcion[0], texto.descripcion[1], texto.descripcion[2], texto.descripcion[3]);
    return true;
  }
}
