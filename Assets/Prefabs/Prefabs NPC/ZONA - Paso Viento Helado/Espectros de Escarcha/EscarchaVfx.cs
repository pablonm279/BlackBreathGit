using UnityEngine;

// VFX puntuales de los Espectros de Escarcha. Paleta: celeste glacial. Todo procedural (VfxKit), sin arte extra.
public static class EscarchaVfx
{
    public static readonly Color Celeste = new Color(0.55f, 0.88f, 1f);
    public static readonly Color Hielo = new Color(0.86f, 0.97f, 1f);
    public static readonly Color Profundo = new Color(0.25f, 0.55f, 0.85f);

    static VfxKit.Particulas Esquirlas(float radio, float velMax, int _ = 0)
    {
        return new VfxKit.Particulas
        {
            radio = radio, velMin = 0.2f, velMax = velMax, tamMin = 0.018f, tamMax = 0.04f,
            vidaMin = 0.35f, vidaMax = 0.7f, gravedad = 0.5f, alphaPico = 0.85f
        };
    }

    /// <summary>Golpe de frio sobre un objetivo (Roce, Aullido y Abrazo).</summary>
    public static void Impacto(Unidad objetivo, int resultado)
    {
        if (objetivo == null) { return; }
        float k = resultado >= 3 ? 1.5f : resultado == 1 ? 0.7f : 1f;
        Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);
        VfxKit.Destello(pecho, Celeste, 0.2f, 0.75f * k, 0.3f, 0.5f);
        VfxKit.Rafaga(pecho, Hielo, Celeste, Mathf.RoundToInt(7 * k), Esquirlas(0.12f, 0.9f * k));
        if (resultado >= 3)
        {
            VfxKit.AnilloVertical(pecho, Hielo, 0.2f, 1.1f, 0.35f, 0.5f);
        }
    }

    /// <summary>
    /// Abrazo del Invierno, en tres tiempos y sin apuro: el frio se cierra sobre el objetivo (anillos y motas que
    /// convergen), se condensa en una columna y estalla en una onda de hielo con esquirlas y niebla.
    /// </summary>
    public static void Abrazo(Unidad objetivo)
    {
        if (objetivo == null) { return; }
        Vector3 pies = VfxKit.Pies(objetivo);
        Vector3 pecho = VfxKit.Pecho(objetivo, 0.5f);

        // 1) Cierre (0 - 0.7 s): todo converge hacia el objetivo.
        VfxKit.AnilloVertical(pecho, Hielo, 1.6f, 0.35f, 0.7f, 0.4f);
        VfxKit.AnilloSuelo(pies, Celeste, 1.4f, 0.5f, 0.7f, 0.4f);
        VfxKit.Rafaga(pecho, Hielo, Celeste, 10,
            new VfxKit.Particulas { forma = ParticleSystemShapeType.Sphere, radio = 0.6f, velMin = -1.1f, velMax = -0.5f, tamMin = 0.02f, tamMax = 0.05f, vidaMin = 0.55f, vidaMax = 0.8f, alphaPico = 0.85f, picoEn = 0.5f });

        // 2) Condensacion (0.25 - 1.2 s): columna de escarcha que sube.
        VfxKit.Columna(pies, Hielo, 0.55f, 1.5f, 0.8f, 0.26f, 0.25f);

        // 3) Estallido (0.7 s): flash, onda, esquirlas, niebla y un golpe de camara.
        VfxKit.Destello(pecho, Hielo, 0.25f, 1.1f, 0.5f, 0.45f, 0.7f);
        VfxKit.AnilloSuelo(pies, Celeste, 0.4f, 1.6f, 0.7f, 0.4f, 0.7f);
        VfxKit.Rafaga(pecho, Hielo, Celeste, 12, Esquirlas(0.18f, 1.0f), 0.7f);
        VfxKit.Humo(pies + new Vector3(0f, VfxKit.Cas * 0.3f, 0f), new Color(0.7f, 0.9f, 1f), 5, 0.35f, 0.15f, 0.3f, 0.22f, 0.12f, 0.75f);
        GulekGulRetardador.Ejecutar(0.7f, () =>
        {
            GulekGulVfx.OndaDeChoque(pecho, 1.1f, new Color(Celeste.r, Celeste.g, Celeste.b, 0.5f), 0.6f, 1);
        });
    }

    /// <summary>Una Trampa de Hielo se forma en la casilla.</summary>
    public static void TrampaCrea(Casilla casilla, float retraso = 0f)
    {
        if (casilla == null) { return; }
        Vector3 suelo = casilla.transform.position;
        VfxKit.AnilloSuelo(suelo, Celeste, 0.15f, 0.8f, 0.4f, 0.45f, retraso);
        VfxKit.Rafaga(suelo + new Vector3(0f, VfxKit.Cas * 0.08f, 0f), Hielo, Celeste, 5, Esquirlas(0.15f, 0.7f), retraso);
    }

    /// <summary>Alguien pisa una Trampa de Hielo: el hielo revienta bajo sus pies.</summary>
    public static void TrampaActiva(Unidad unidad)
    {
        if (unidad == null) { return; }
        Vector3 pies = VfxKit.Pies(unidad);
        Vector3 pecho = VfxKit.Pecho(unidad, 0.45f);
        VfxKit.Destello(pies + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Hielo, 0.25f, 1.1f, 0.3f, 0.7f);
        VfxKit.AnilloSuelo(pies, Hielo, 0.2f, 1.5f, 0.45f, 0.75f);
        VfxKit.Columna(pies, Hielo, 0.4f, 1.1f, 0.4f, 0.4f);
        VfxKit.AnilloVertical(pecho, Celeste, 0.2f, 1.0f, 0.3f, 0.5f, 0.05f);
        VfxKit.Rafaga(pies + new Vector3(0f, VfxKit.Cas * 0.15f, 0f), Hielo, Celeste, 16,
            new VfxKit.Particulas { radio = 0.2f, velMin = 0.5f, velMax = 1.7f, tamMin = 0.02f, tamMax = 0.05f, vidaMin = 0.35f, vidaMax = 0.7f, gravedad = 0.9f, ascenso = 0.5f, alphaPico = 0.9f });
        GulekGulVfx.SacudirCamara(0.07f, 0.12f);
    }

    /// <summary>Brotan Picos de Escarcha del suelo.</summary>
    public static void PicosBrotan(Vector3 suelo)
    {
        VfxKit.AnilloSuelo(suelo, Celeste, 0.2f, 0.9f, 0.4f, 0.4f);
        VfxKit.Rafaga(suelo + new Vector3(0f, VfxKit.Cas * 0.1f, 0f), Hielo, Celeste, 6, Esquirlas(0.15f, 0.8f));
    }

    /// <summary>Los picos hieren a quien los golpea cuerpo a cuerpo.</summary>
    public static void PicoRebote(Unidad herido)
    {
        if (herido == null) { return; }
        VfxKit.Destello(VfxKit.Pecho(herido, 0.4f), Hielo, 0.15f, 0.5f, 0.25f, 0.45f);
        VfxKit.Rafaga(VfxKit.Pecho(herido, 0.4f), Hielo, Celeste, 5, Esquirlas(0.1f, 0.8f));
    }

    /// <summary>El Grito devora un pico: hilo de frio hacia su pecho y destello.</summary>
    public static void Absorcion(Unidad grito, Vector3 posPico)
    {
        if (grito == null) { return; }
        Vector3 pecho = VfxKit.Pecho(grito, 0.55f);
        VfxKit.Linea(posPico + new Vector3(0f, VfxKit.Cas * 0.2f, 0f), pecho, Celeste, 0.07f, 0.45f, 0.6f);
        VfxKit.Rafaga(posPico + new Vector3(0f, VfxKit.Cas * 0.2f, 0f), Hielo, Celeste, 6,
            new VfxKit.Particulas { radio = 0.15f, velMin = 0.1f, velMax = 0.5f, ascenso = 0.4f, alphaPico = 0.8f });
        VfxKit.Destello(pecho, Celeste, 0.25f, 0.9f, 0.4f, 0.45f, 0.3f);
    }
}
