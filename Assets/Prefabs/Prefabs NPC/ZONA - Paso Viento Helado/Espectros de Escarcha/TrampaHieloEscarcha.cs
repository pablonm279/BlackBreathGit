using UnityEngine;

// Trampa de hielo dejada por el Abrazo del Invierno: Reflejos CD 14 o 2d10 de frio.
public class TrampaHieloEscarcha : Trampa
{
    private const int CdReflejos = 14;

    public void Inicializar()
    {
        nombre = "Trampa de Hielo";
        intDificultadVer = 0;
        intUsos = 1;
        intDuracionTurnos = 3;
        esPersistente = false;
        esTrampaFavorable = false;

        ActivarVFXModeloTrampa();
    }

    public override void AplicarEfectosTrampa(Unidad unidad)
    {
        // Los espectros y las unidades inmunes al frio caminan sobre el hielo sin activarlo.
        if (unidad == null || unidad.TieneTag("Etereo") || unidad.ObtenerResistenciaA(2) >= 50f)
        {
            return;
        }

        AudioCombateVariado.Sonar("AudioNPC/Acciones/IARoceGelido", .54f, .22f);
        EscarchaVfx.TrampaActiva(unidad);

        if (unidad.TiradaSalvacion(2, CdReflejos))
        {
            int danio = Random.Range(1, 11) + Random.Range(1, 11); // 2d10
            unidad.RecibirDanio(danio, 5, false, unidadCreadora);
        }

        ReducirUsos();
    }

    // Solo VFX (sin sprite): charco helado, anillo, grietas y motas que se leen de lejos.
    void ActivarVFXModeloTrampa()
    {
        Casilla casilla = GetComponent<Casilla>();
        if (casilla == null) { return; }

        TrampaHieloVisual visual = TrampaHieloVisual.Crear(casilla.transform.position, 3);
        GOvfx = visual.gameObject;
    }

    public override string ObtenerTextoHover()
    {
        const string texto = "<color=#8fe3ff>Trampa de Hielo</color>\nQuien entre y falle Reflejos (CD 14) recibe 2d10 de frío.";
        return TRADU.i != null ? TRADU.i.Traducir(texto) : texto;
    }
}
