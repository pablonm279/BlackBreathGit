using UnityEngine;

internal static class AudioDuelista
{
    private const string Ruta = "AudioDuelista/";

    internal static void Accion(string clip)
    {
        switch (clip)
        {
            case "Dash": AudioCombateVariado.Sonar(Ruta + clip, .55f, .21f); break;
            case "Esquiva": case "Tambaleo": AudioCombateVariado.Sonar(Ruta + clip, .61f, .15f); break;
            case "Caida": AudioCombateVariado.Sonar(Ruta + clip, .8f, .12f); break;
            case "EnGarde": case "Riposte": case "Aire":
                AudioCombateVariado.Sonar(Ruta + clip, .75f, .25f); break;
            case "Estocada": case "AFondo": case "Punta": case "Carga":
                AudioCombateVariado.Sonar(Ruta + clip, .69f, .1f); break;
        }
    }

    internal static void Voz(int indice)
    {
        AudioCombateVariado.Sonar(Ruta + "Voz", .75f, .17f, 3, indice + 1);
    }

    internal static void Impacto(string acento, int resultado)
    {
        // La unidad que recibe el golpe ya aporta el sonido del tipo de daño.
        if (resultado <= 0) AudioCombateVariado.Sonar(Ruta + "Fallo", .48f, .12f);
        else if (resultado == 1) AudioCombateVariado.Sonar(Ruta + "Roce", .6f, .09f);
        else
        {
            AudioCombateVariado.Sonar(Ruta + acento, acento == "Corte" ? .51f : .67f, .085f);
            if (resultado >= 3) AudioCombateVariado.Sonar(Ruta + "Critico", .54f, .13f);
        }
    }

    // Estos iconos reproducen el sonido antiguo con retraso. Solo silenciar esta instancia.
    internal static void SoloImagen(GameObject instancia)
    {
        foreach (var icono in instancia.GetComponentsInChildren<HabilidadIconVFX>(true))
        {
            icono.playSfx = false;
            icono.sfxVolume = 0f;
        }
    }
}
