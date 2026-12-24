using UnityEngine;

internal static class AudioNPC
{
    const string Ruta = "AudioNPC/";

    // uNombre es la clave original, antes de traducirla para la interfaz.
    internal static (string voz, string familia) Perfil(Unidad unidad)
    {
        if (unidad == null) return default;
        switch (unidad.uNombre)
        {
            case "Desertor": return unidad.GetComponent<AtaqueArcoDesertor>() != null
                ? ("Desertor2", "Cuero") : ("Desertor1", "Hierro");
            case "Alabardero Vengador de Kadryn": return ("AlabarderoVengador", "Hierro");
            case "Alimaña Corrompida": return ("AlimaniaCorrompida", "Corrupto");
            case "Árbol de los Lamentos": return ("ArbolLamentos", "Madera");
            case "Arbol Vengativo": return ("ArbolMaldito", "Madera");
            case "Arquero Vengador de Kadryn": return ("ArqueroVengador", "Hierro");
            case "Bruja Kale'Tav": return ("BrujaKaleTav", "Sombra");
            case "Bruja Quemada": return ("BrujaQuemada", "Sombra");
            case "Caníbal Kale'Tav": return ("CanibalKaleTav", "Tribal");
            case "Devorador Corrompido": return ("DevoradorCorrompido", "Corrupto");
            case "Draco de Hielo": return ("DracodeHielo", "Escarcha");
            case "Driada Quemada": return ("DriadaQuemada", "Madera");
            case "Efigie Animada": return ("EfigieAnimada", "Madera");
            case "Espectro del Bosque": return ("EspectrodelBosque", "Sombra");
            case "Faagdan": return ("Faagdan", "Coloso");
            case "Fuego Fatuo": return ("FuegoFatuo", "Arcano");
            case "Goblin": return ("GoblinPrueba", "Cuero");
            case "Grito de Escarcha": return ("GritodeEscarcha", "Escarcha");
            case "Guerrero Corrompido": return ("GuerreroCorrompido", "Corrupto");
            case "Guerrero Kale'Tav": return ("GuerreroKaleTav", "Tribal");
            case "Gulek-Gul": return ("GulekGul", "Coloso");
            case "Ladrón": return ("Ladron", "Cuero");
            case "Lancero Kale'Tav": return ("LanceroKaleTav", "Tribal");
            case "Lobo Ígneo":
            case "Lobo Alfa Espectral": return ("LoboAlfaEspectral", "Bestia");
            case "Lobo Espectral": return ("LoboEspectral", "Bestia");
            case "Manifestación Arcana": return ("ManifestacionArcana", "Arcano");
            case "Lancero": return ("Miliciano1", "Hierro");
            case "Ballestero": return ("Miliciano2", "Cuero");
            case "Oso Espectral": return ("OsoEspectral", "Bestia");
            case "Pájaro Rompe-Hielos": return ("PajaroRompehielos", "Alado");
            case "Perro Adiestrado": return ("PerroAdiestrado", "Bestia");
            case "Predicador del Aliento Negro": return ("PredicadordelAlientoNegro", "Sombra");
            case "Pústula Corrompida": return ("PustulaCorrompida", "Corrupto");
            case "Raíz Maldita": return ("RaizMaldita", "Madera");
            case "Raiz-Viva Ardiendo": return ("RaizArdiendo", "Brasa");
            case "Rufián con Ballesta": return ("RufianConBallesta", "Cuero");
            case "Rufián con Mazo": return ("RufianConMazo", "Hierro");
            case "Rufián Espadachín": return ("RufianEspadachin", "Cuero");
            case "Soldado Vengador de Kadryn": return ("SoldadoVengador", "Hierro");
            case "Suspiro de Escarcha": return ("SuspirodeEscarcha", "Escarcha");
            case "Tótem Ritual": return ("TotemRitualKaleTav", "Madera");
            case "Treant Espectral": return ("TreantEspectral", "Madera");
            case "Vagranilo": return ("Vagranilo", "Alado");
            case "Vagranilo Mayor": return ("VagraniloMayor", "Alado");
            case "Zarkil Acechador": return ("ZarkilAcechador", "Zarkil");
            case "Zarkil Alado": return ("ZarkilAlado", "Alado");
            case "Comandante Zarkil": return ("ZarkilComandante", "Zarkil");
            case "Zarkil Guerrero": return ("ZarkilGuerrero", "Zarkil");
            case "Zarkil Vociferador": return ("ZarkilVociferador", "Zarkil");
            case "Zarkilever": return ("Zarkilever", "Zarkil");
        }
        // Las invocaciones pueden cambiar de nombre al aparecer.
        if (!unidad.TryGetComponent<IAHabilidad>(out var habilidad)) return default;
        switch (habilidad)
        {
            case IAPrimerGolpeAlabardero _:
            case IAGolpeAlabarda _:
                return ("AlabarderoVengador", "Hierro");
            case IAAlimaniaAcido _:
            case IAAlimaniaProliferar _:
                return ("AlimaniaCorrompida", "Corrupto");
            case AtaqueVaina _:
            case CrecimientoEspinoso _:
            case Lamentodelbosque _:
                return ("ArbolLamentos", "Madera");
            case IALlamadaEspectral _:
            case IACondenaRaices _:
                return ("ArbolMaldito", "Madera");
            case IAArqueroVengador _:
                return ("ArqueroVengador", "Hierro");
            case IAGolpeBastonBruja _:
            case FerenesiDeAsesinato _:
            case IADescargaMaldita _:
            case IAAtaqueCuervo _:
                return ("BrujaKaleTav", "Sombra");
            case IACondenaFerozBruja _:
            case IAInvocarRaizMalditaBruja _:
                return ("BrujaQuemada", "Sombra");
            case GarraCanibalKaleTav _:
                return ("CanibalKaleTav", "Tribal");
            case GolpeDesertor _:
                return ("Desertor1", "Hierro");
            case AtaqueArcoDesertor _:
                return ("Desertor2", "Cuero");
            case IADevorarSangre _:
            case IAGarraDevorador _:
                return ("DevoradorCorrompido", "Corrupto");
            case IAAlientoHelado _:
            case IAGarraDracoHielo _:
            case IAPicadoGelido _:
            case IAEscamasEscarcha _:
                return ("DracodeHielo", "Escarcha");
            case RafagaEspinas _:
            case Enredar _:
            case CariciadelBosque _:
                return ("DriadaQuemada", "Madera");
            case IACorteHozEfigie _:
                return ("EfigieAnimada", "Madera");
            case GolpeEspectroBosque _:
            case Perdicion _:
                return ("EspectrodelBosque", "Sombra");
            case IAGarraFaagdan _:
            case IAEmbestidaFaagdan _:
            case IAMordiscoFaagdan _:
                return ("Faagdan", "Coloso");
            case GolpeFuegoFatuo _:
                return ("FuegoFatuo", "Arcano");
            case IAArcoGoblin _:
                return ("GoblinPrueba", "Cuero");
            case IAAullidoGelido _:
            case IAAbrazoInvierno _:
                return ("GritodeEscarcha", "Escarcha");
            case IAGarraGuerreroCorrompido _:
                return ("GuerreroCorrompido", "Corrupto");
            case IAGolpeHachaTribal _:
                return ("GuerreroKaleTav", "Tribal");
            case IALevantarMartillo _:
            case IAMartilloPesado _:
            case IADebatirTacticas _:
            case IAPisoton _:
            case IALanzarRoca _:
                return ("GulekGul", "Coloso");
            case EspadaCortaLadron _:
            case LadronEnvenenarArma _:
                return ("Ladron", "Cuero");
            case IALanzaTribalproy _:
            case IAImprovisarTrampas _:
                return ("LanceroKaleTav", "Tribal");
            case AullidoDeLaManada _:
            case IAAullidoDeFuego _:
            case IAGarraIgnea _:
            case IAMordiscoArdiente _:
                return ("LoboAlfaEspectral", "Bestia");
            case IAGarraEspectral _:
                return ("LoboEspectral", "Bestia");
            case GolpeManifestacion _:
            case Manifestacion_Descargaarcana _:
                return ("ManifestacionArcana", "Arcano");
            case GolpeMiliciano1 _:
                return ("Miliciano1", "Hierro");
            case BallestaMiliciano _:
                return ("Miliciano2", "Cuero");
            case IAGarraOsoEspectral _:
                return ("OsoEspectral", "Bestia");
            case IAPicotazoRompehielo _:
            case IALevantarVuelo _:
                return ("PajaroRompehielos", "Alado");
            case IAMordidaPerroAdiestrado _:
                return ("PerroAdiestrado", "Bestia");
            case IAOracionKadryn _:
            case IARayoNecrotico _:
            case IALiturgiaPutrefaccion _:
                return ("PredicadordelAlientoNegro", "Sombra");
            case IAPustulaCorrompida _:
                return ("PustulaCorrompida", "Corrupto");
            case AtaqueRaiz _:
                return ("RaizMaldita", "Madera");
            case IAAtaqueRaizArdiente _:
            case IAEnterrarRaizFuego _:
                return ("RaizArdiendo", "Brasa");
            case IAEmpujonRufian _:
            case IABallestaRufian _:
                return ("RufianConBallesta", "Cuero");
            case IAGolpeMazoRufian _:
                return ("RufianConMazo", "Hierro");
            case IAEspadaLargaRufian _:
            case IALanzamientoDagaRufian _:
                return ("RufianEspadachin", "Cuero");
            case IAGolpeMazoKadryn _:
                return ("SoldadoVengador", "Hierro");
            case IARoceGelido _:
                return ("SuspirodeEscarcha", "Escarcha");
            case IAProgresoRitual _:
                return ("TotemRitualKaleTav", "Madera");
            case GolpeEnredadera _:
                return ("TreantEspectral", "Madera");
            case IAMordidaVagranilo _:
            case IAChirridoVagranilo _:
                return ("Vagranilo", "Alado");
            case IAMordidaVagraniloMayor _:
            case IAChirridoMayor _:
                return ("VagraniloMayor", "Alado");
            case IARayoZarkil _:
                return ("ZarkilAlado", "Alado");
            case IALlamaDaZarkil _:
            case IARayoZarkilComandante _:
            case IAVictimaMasacre _:
                return ("ZarkilComandante", "Zarkil");
            case IAMiradadeMasacre _:
            case GarraZarkilGuerrero _:
                return ("ZarkilGuerrero", "Zarkil");
            case IAZarkilGrito _:
                return ("ZarkilVociferador", "Zarkil");
            case IALenguetazo _:
            case IAGarraZarkilever _:
                return ("Zarkilever", "Zarkil");
            default: return default;
        }
    }

    internal static bool Evento(Unidad unidad, string evento, float nivel, float intervalo)
    {
        var perfil = Perfil(unidad);
        if (perfil.familia == null) return false;
        AudioCombateVariado.Sonar(Ruta + perfil.familia + "/" + evento, nivel, intervalo);
        return true;
    }

    internal static bool Dolor(Unidad unidad)
    {
        var perfil = Perfil(unidad);
        if (perfil.voz == null) return false;
        if (unidad.HP_actual > 0f)
        {
            bool original = perfil.voz is "Vagranilo" or "VagraniloMayor";
            AudioCombateVariado.Sonar(Ruta + "Voces/" + perfil.voz, .65f, .19f, tomaOriginal: original);
        }
        return true;
    }

    internal static void Animacion(IAHabilidad habilidad)
    {
        // El aullido y la llamada suenan en sus prefabs, los proyectiles y rayos al lanzarse.
        switch (habilidad)
        {
            case AullidoDeLaManada _:
            case IALlamadaEspectral _:
            case AtaqueArcoDesertor _:
            case BallestaMiliciano _:
            case IAAlimaniaAcido _:
            case IAArcoGoblin _:
            case IAArqueroVengador _:
            case IABallestaRufian _:
            case IAEnterrarRaizFuego _:
            case IALanzaTribalproy _:
            case IARayoZarkil _:
            case IARayoZarkilComandante _:
            case Manifestacion_Descargaarcana _:
            case RafagaEspinas _:
                return;
            default:
                Accion(habilidad);
                break;
        }
    }

    internal static void Accion(IAHabilidad habilidad)
    {
        // Estas siete acciones tienen una toma propia. Las trampas y reacciones conservan su banco.
        if (habilidad is IAAlientoHelado or IAPicadoGelido or IAEscamasEscarcha or IAGarraDracoHielo
            or IARoceGelido or IAAullidoGelido or IAAbrazoInvierno)
        {
            AudioCombateVariado.Sonar(Ruta + "Acciones/Escarcha/" + habilidad.GetType().Name, .66f, .11f, variante: 1);
            return;
        }

        AudioCombateVariado.Sonar(Ruta + "Acciones/" + habilidad.GetType().Name, .66f, .11f);
    }

    internal static void Impacto(Unidad unidad, int resultado)
    {
        if (resultado <= 0) return;
        Evento(unidad, resultado == 1 ? "Roce" : "Impacto", .52f, .13f);
        if (resultado == 3) Evento(unidad, "Critico", .59f, .17f);
    }

    internal static GameObject Proyectil(IAHabilidad habilidad, GameObject prefab)
    {
        Accion(habilidad);
        return AudioClases.Visual(prefab, prefab.transform.position, prefab.transform.rotation);
    }

    internal static GameObject Estado(GameObject prefab, Transform padre)
    {
        var copia = AudioClases.Visual(prefab, padre.TransformPoint(prefab.transform.localPosition),
            padre.rotation * prefab.transform.localRotation, padre);
        copia.transform.localScale = prefab.transform.localScale;
        return copia;
    }
}
