using UnityEngine;

// Servicio de mejora del Herrero: sube el nivel de Mejora (+1 / +2 / +3) de armas y armaduras, nunca la rareza.
// - Maximo 2 mejoras del herrero por item (Item.mejorasHerrero) y nunca mas de +3 en total.
// - Costo = porcentaje del precio del item segun el nivel al que sube: +1 160%, +2 240%, +3 320%.
// - Armas: el nivelMejora suma +1 Ataque y +5% de dano por nivel en combate (AdministradorEscenas).
// - Armaduras: se suma Armadura/Defensa directo en los campos del item (mismos valores que el rasgo "Mejora" procedural).
// - Guardado: las mejoras del herrero viajan como sufijo del id del item (ver ItemSaveCatalog) y se vuelven a aplicar al cargar.
public static class HerreriaMejoras
{
    public const int MaxMejorasPorItem = 2;
    public const int NivelMaximo = 3;
    private static readonly float[] PorcentajeCosto = { 0f, 1.60f, 2.40f, 3.20f };

    public static bool Admite(Item item)
    {
        return item is Arma || item is Armadura;
    }

    public static bool PuedeMejorar(Item item)
    {
        return Admite(item) && item.mejorasHerrero < MaxMejorasPorItem && item.nivelMejora < NivelMaximo;
    }

    public static int NivelDestino(Item item)
    {
        return item != null ? Mathf.Clamp(item.nivelMejora + 1, 1, NivelMaximo) : 0;
    }

    public static int Costo(Item item)
    {
        if (!PuedeMejorar(item)) { return 0; }
        int costoAnterior = Mathf.Max(10, Mathf.RoundToInt(item.iPrecio * PorcentajeCosto[NivelDestino(item)]));
        return item is Arma ? Mathf.RoundToInt(costoAnterior * 1.12f) : costoAnterior;
    }

    // Aplica una mejora. Devuelve false si el item no admite mas mejoras o no se pudo resolver su id de guardado
    // (sin id no se podria restaurar la mejora al cargar la partida).
    public static bool Aplicar(Item item, ItemDatabase database)
    {
        if (!PuedeMejorar(item)) { return false; }
        if (string.IsNullOrEmpty(ItemSaveCatalog.ResolveItemId(item, database))) { return false; }

        AplicarPaso(item);
        item.mejorasHerrero++;
        return true;
    }

    // Restauracion desde guardado: vuelve a aplicar las mejoras del herrero sobre el item base recien instanciado.
    public static void Reaplicar(Item item, int cantidad)
    {
        if (item == null || !Admite(item)) { return; }

        for (int i = 0; i < cantidad && item.mejorasHerrero < MaxMejorasPorItem && item.nivelMejora < NivelMaximo; i++)
        {
            AplicarPaso(item);
            item.mejorasHerrero++;
        }
    }

    private static void AplicarPaso(Item item)
    {
        int antes = item.nivelMejora;
        int despues = antes + 1;
        item.nivelMejora = despues;

        Armadura armadura = item as Armadura;
        if (armadura != null)
        {
            armadura.buffArmadura += CatalogoModificadoresArma.ArmaduraPorMejora(despues) - CatalogoModificadoresArma.ArmaduraPorMejora(antes);
            armadura.buffDefensa += CatalogoModificadoresArma.DefensaPorMejora(despues) - CatalogoModificadoresArma.DefensaPorMejora(antes);
        }

        // Los items procedurales muestran el "+N" desde nivelMejora (tooltip); los hechos a mano llevan el "+N" en el nombre.
        if (!EsProcedural(item)) { ActualizarSufijoNombre(item, antes, despues); }
        else { ActualizarNombreBaseProcedural(item, antes, despues); }
    }

    // Procedural sobre una base hecha a mano ("Armadura de Cuero +1"): el titulo del tooltip sale de data.nombreBase, que ya trae el "+N".
    private static void ActualizarNombreBaseProcedural(Item item, int antes, int despues)
    {
        ArmaProceduralData data = null;
        Arma arma = item as Arma;
        if (arma != null) { data = arma.procedural; }
        Armadura armadura = item as Armadura;
        if (armadura != null) { data = armadura.procedural; }
        if (data == null || string.IsNullOrEmpty(data.nombreBase) || antes <= 0) { return; }

        string viejo = "+" + antes;
        string nombre = data.nombreBase.TrimEnd();
        if (nombre.EndsWith(viejo, System.StringComparison.Ordinal))
        {
            data.nombreBase = nombre.Substring(0, nombre.Length - viejo.Length) + "+" + despues;
        }
    }

    private static bool EsProcedural(Item item)
    {
        Arma arma = item as Arma;
        if (arma != null) { return arma.procedural != null && !string.IsNullOrEmpty(arma.procedural.baseItemId); }
        Armadura armadura = item as Armadura;
        return armadura != null && armadura.procedural != null && !string.IsNullOrEmpty(armadura.procedural.baseItemId);
    }

    private static void ActualizarSufijoNombre(Item item, int antes, int despues)
    {
        string nombre = string.IsNullOrEmpty(item.sNombreItem) ? string.Empty : item.sNombreItem.TrimEnd();
        if (antes > 0)
        {
            string viejo = "+" + antes;
            if (nombre.EndsWith(viejo, System.StringComparison.Ordinal))
            {
                nombre = nombre.Substring(0, nombre.Length - viejo.Length).TrimEnd();
            }
        }

        item.sNombreItem = (nombre.Length > 0 ? nombre + " " : string.Empty) + "+" + despues;
    }

    // Nombre traducido y sin el "+N" final (para los mensajes del registro).
    public static string NombreSinMejora(Item item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.sNombreItem)) { return "item"; }
        string nombre = System.Text.RegularExpressions.Regex.Replace(item.sNombreItem.Trim(), @"\s*\+\d+$", string.Empty);
        return TRADU.i != null ? TRADU.i.Traducir(nombre) : nombre;
    }

    private static string T3(string es, string en, string pt, string zh = null)
    {
        int i = CatalogoModificadoresArma.IdiomaActual();
        return i == 1 ? TextosEquipoZh.Z(en, zh) : i == 2 ? pt : es;
    }

    // "+1 Ataque · +5% daño" (arma) / "+3 Armadura · +1 Defensa" (armadura): lo que suma el proximo nivel.
    public static string TextoVistaPrevia(Item item)
    {
        if (!PuedeMejorar(item)) { return string.Empty; }

        if (item is Armadura)
        {
            int antes = item.nivelMejora, despues = antes + 1;
            int arm = CatalogoModificadoresArma.ArmaduraPorMejora(despues) - CatalogoModificadoresArma.ArmaduraPorMejora(antes);
            int def = CatalogoModificadoresArma.DefensaPorMejora(despues) - CatalogoModificadoresArma.DefensaPorMejora(antes);
            string t = "+" + arm + " " + T3("Armadura", "Armor", "Armadura");
            if (def > 0) { t += "  ·  +" + def + " " + T3("Defensa", "Defense", "Defesa"); }
            return t;
        }

        return "+1 " + T3("Ataque", "Attack", "Ataque") + "  ·  +5% " + T3("daño", "damage", "dano");
    }
}
