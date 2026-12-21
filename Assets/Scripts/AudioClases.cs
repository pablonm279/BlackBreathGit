using UnityEngine;

internal static class AudioClases
{
    private static Transform inactivo;

    private static string Carpeta(Unidad unidad) => unidad switch
    {
        ClaseAcechador _ => "AudioClases/Acechador/",
        ClaseAlabardero _ => "AudioClases/Alabardero/",
        ClaseCanalizador _ => "AudioClases/Canalizador/",
        ClaseExplorador _ => "AudioClases/Explorador/",
        ClasePurificadora _ => "AudioClases/Purificadora/",
        _ => null
    };

    internal static bool Evento(Unidad unidad, string nombre, float nivel, float intervalo, int variante = 0)
    {
        string carpeta = Carpeta(unidad);
        if (carpeta == null) return false;
        AudioCombateVariado.Sonar(carpeta + nombre, nivel, intervalo, 3, variante);
        return true;
    }

    // Una sola mezcla por hechizo, sin alternar con las variantes del banco general.
    internal static void Magia(string nombre, float nivel = .65f, float intervalo = .15f)
        => AudioCombateVariado.Sonar("AudioClases/Magia/" + nombre, nivel, intervalo, variante: 1);

    internal static void Activar(Unidad unidad, Habilidad habilidad)
    {
        // Los proyectiles suenan al salir, incluso cuando una acción lanza varios.
        if (Carpeta(unidad) == null) return;
        switch (habilidad)
        {
            case Acechar _ when unidad is ClaseExplorador: Evento(unidad, nameof(Acechar), .65f, .15f); break;
            case AcumulacionInestable _ when unidad is ClaseCanalizador: Magia(nameof(AcumulacionInestable)); break;
            case AcumularEnergia _ when unidad is ClaseCanalizador: Magia(nameof(AcumularEnergia)); break;
            case ArrojarAbrojos _ when unidad is ClaseAcechador: Evento(unidad, nameof(ArrojarAbrojos), .65f, .15f); break;
            case Asesinar _ when unidad is ClaseAcechador: Evento(unidad, nameof(Asesinar), .65f, .15f); break;
            case AtaqueAlabarda _ when unidad is ClaseAlabardero: Evento(unidad, nameof(AtaqueAlabarda), .65f, .15f); break;
            case AtaqueBaculoLlamaSacra _ when unidad is ClasePurificadora: Magia(nameof(AtaqueBaculoLlamaSacra)); break;
            case AtaqueEspadaCorta _ when unidad is ClaseAcechador: Evento(unidad, nameof(AtaqueEspadaCorta), .65f, .15f); break;
            case AtaqueEspadaCortaArcana _ when unidad is ClaseAcechador: Magia(nameof(AtaqueEspadaCortaArcana)); break;
            case AtaqueEspadaCortaConsumevida _ when unidad is ClaseAcechador: Magia(nameof(AtaqueEspadaCortaConsumevida)); break;
            case AtaqueEspadaCortaFilonegro _ when unidad is ClaseAcechador: Magia(nameof(AtaqueEspadaCortaFilonegro)); break;
            case BombaDeHumo _ when unidad is ClaseAcechador: Evento(unidad, nameof(BombaDeHumo), .65f, .15f); break;
            case CastigaraLosMalvados _ when unidad is ClasePurificadora: Magia(nameof(CastigaraLosMalvados)); break;
            case Coordinar _ when unidad is ClaseAlabardero: Evento(unidad, nameof(Coordinar), .65f, .15f); break;
            case CorteDaga _ when unidad is ClaseExplorador: Evento(unidad, nameof(CorteDaga), .65f, .15f); break;
            case CorteIncapacitante _ when unidad is ClaseAcechador: Evento(unidad, nameof(CorteIncapacitante), .65f, .15f); break;
            case DescargaDesintegradora _ when unidad is ClaseCanalizador: Magia(nameof(DescargaDesintegradora)); break;
            case Distraer _ when unidad is ClaseAcechador: Evento(unidad, "DistraerAmague", .70f, .15f, 1); break;
            case Enmendar _ when unidad is ClasePurificadora: Magia(nameof(Enmendar)); break;
            case EscudoEnergetico _ when unidad is ClaseCanalizador: Magia(nameof(EscudoEnergetico)); break;
            case EscudodeFe _ when unidad is ClasePurificadora: Magia(nameof(EscudodeFe)); break;
            case Fanfarronear _ when unidad is ClaseAlabardero: Evento(unidad, nameof(Fanfarronear), .65f, .15f); break;
            case Fogata _ when unidad is ClaseExplorador: Evento(unidad, nameof(Fogata), .65f, .15f); break;
            case Gancho _ when unidad is ClaseAlabardero: Evento(unidad, nameof(Gancho), .65f, .15f); break;
            case GolpeBaston _ when unidad is ClasePurificadora: Evento(unidad, nameof(GolpeBaston), .65f, .15f); break;
            case GolpeDeAsta _ when unidad is ClaseAlabardero: Evento(unidad, nameof(GolpeDeAsta), .65f, .15f); break;
            case HaciaLasSombras _ when unidad is ClaseAcechador: Magia(nameof(HaciaLasSombras)); break;
            case HojaDeEnergia _ when unidad is ClaseCanalizador: Magia(nameof(HojaDeEnergia)); break;
            case ImprovisarFlechas _ when unidad is ClaseExplorador: Evento(unidad, nameof(ImprovisarFlechas), .65f, .15f); break;
            case Instatransporte _ when unidad is ClaseCanalizador: Magia(nameof(Instatransporte)); break;
            case LuzCegadora _ when unidad is ClasePurificadora: Magia(nameof(LuzCegadora)); break;
            case ManifestacionArcana _ when unidad is ClaseCanalizador: Magia(nameof(ManifestacionArcana)); break;
            case MarcarPresa _ when unidad is ClaseExplorador: Evento(unidad, nameof(MarcarPresa), .65f, .15f); break;
            case PasoAlCostado _ when unidad is ClaseAlabardero: Evento(unidad, nameof(PasoAlCostado), .65f, .15f); break;
            case PilaresDeLuz _ when unidad is ClasePurificadora: Magia(nameof(PilaresDeLuz)); break;
            case Purificacion _ when unidad is ClasePurificadora: Magia(nameof(Purificacion)); break;
            case Ruptura _ when unidad is ClaseAlabardero: Evento(unidad, nameof(Ruptura), .65f, .15f); break;
            case SalmoPurificador _ when unidad is ClasePurificadora: Magia(nameof(SalmoPurificador)); break;
            case SifonArcano _ when unidad is ClaseCanalizador: Magia(nameof(SifonArcano)); break;
            case Vigilancia _ when unidad is ClaseExplorador: Evento(unidad, nameof(Vigilancia), .65f, .15f); break;
            case ZonaDeControl _ when unidad is ClaseAlabardero: Evento(unidad, nameof(ZonaDeControl), .65f, .15f); break;
        }
    }

    internal static void Impacto(Unidad unidad, int resultado)
    {
        // El fallo ya lo reproduce Habilidad. Limitar los impactos simultáneos de área.
        if (resultado <= 0 || Carpeta(unidad) == null) return;
        Evento(unidad, resultado == 1 ? "Roce" : "Impacto", .56f, .105f);
        if (resultado == 3) Evento(unidad, "Critico", .59f, .16f);
    }

    // Silenciar la copia antes de OnEnable sin cambiar el prefab compartido.
    internal static GameObject Visual(GameObject prefab, Vector3 posicion, Quaternion rotacion, Transform padre = null)
    {
        if (!inactivo)
        {
            var contenedor = new GameObject("Preparar efectos de clase");
            contenedor.SetActive(false);
            inactivo = contenedor.transform;
        }
        var copia = Object.Instantiate(prefab, posicion, rotacion, inactivo);
        foreach (var icono in copia.GetComponentsInChildren<HabilidadIconVFX>(true))
            icono.playSfx = false;
        foreach (var fuente in copia.GetComponentsInChildren<AudioSource>(true))
            fuente.playOnAwake = false;
        copia.transform.SetParent(padre, true);
        return copia;
    }

    internal static GameObject Proyectil(Unidad unidad, string nombre, GameObject prefab)
        => Proyectil(unidad, nombre, prefab, prefab.transform.position, prefab.transform.rotation);

    internal static GameObject Proyectil(Unidad unidad, string nombre, GameObject prefab, Vector3 posicion, Quaternion rotacion)
    {
        if ((unidad is ClaseCanalizador && nombre == nameof(DescargaDePoder)) ||
            (unidad is ClasePurificadora && nombre == nameof(LlamaDivina)))
            Magia(nombre, .67f, .085f);
        else if (!Evento(unidad, nombre, .67f, .085f)) return Object.Instantiate(prefab, posicion, rotacion);
        return Visual(prefab, posicion, rotacion);
    }
}
