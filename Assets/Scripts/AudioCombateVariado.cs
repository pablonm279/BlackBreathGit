using System.Collections.Generic;
using UnityEngine;

// Un banco por escena. Sus fuentes sobreviven a la retirada de la unidad.
internal sealed class AudioCombateVariado : MonoBehaviour
{
    private const int Limite = 8;
    private static AudioCombateVariado banco;
    private readonly List<AudioSource> canales = new List<AudioSource>(Limite);
    private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, int> ultima = new Dictionary<string, int>();
    private readonly Dictionary<string, double> siguiente = new Dictionary<string, double>();
    private readonly System.Random variacion = new System.Random();
    private bool pausado;

    private void OnEnable() => AjustesAudio.VolumenSfxCambiado += Ajustar;
    private void OnDisable() => AjustesAudio.VolumenSfxCambiado -= Ajustar;

    private void Ajustar(float nivel)
    {
        foreach (var canal in canales)
            canal.volume = nivel <= 0f ? 0f : Mathf.Clamp01(AjustesAudio.EscalarVolumenSfx(baseCanal[canal]));
    }

    private void Update()
    {
        bool pausa = BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva;
        if (pausado == pausa) return;
        pausado = pausa;
        foreach (var canal in canales)
        {
            if (pausa) canal.Pause();
            else canal.UnPause();
        }
    }

    internal static void Sonar(string ruta, float nivel, float intervalo, int cantidad = 3, int variante = 0, bool tomaOriginal = false)
    {
        if (!Application.isPlaying || AjustesAudio.ObtenerVolumenSfx() <= 0f) return;
        if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
        if (banco == null) banco = new GameObject("Audio de combate").AddComponent<AudioCombateVariado>();
        banco.Emitir(ruta, nivel, intervalo, cantidad, variante, tomaOriginal);
    }

    private int Elegir(string ruta, int cantidad)
    {
        if (cantidad <= 1) return 1;
        int n = variacion.Next(1, cantidad + 1);
        if (ultima.TryGetValue(ruta, out int anterior) && anterior == n)
            n = n % cantidad + 1;
        ultima[ruta] = n;
        return n;
    }

    private void Emitir(string ruta, float nivel, float intervalo, int cantidad, int variante, bool tomaOriginal)
    {
        double ahora = AudioSettings.dspTime;
        if (siguiente.TryGetValue(ruta, out double umbral) && ahora < umbral) return;
        string clave = ruta + (variante > 0 ? variante : Elegir(ruta, cantidad));
        if (!cache.TryGetValue(clave, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(clave);
            if (clip == null) return;
            cache.Add(clave, clip);
        }
        AudioSource fuente = null;
        foreach (var canal in canales)
            if (!canal.isPlaying && canal.clip != null && ahora >= fin[canal]) { fuente = canal; break; }
        if (fuente == null)
        {
            if (canales.Count >= Limite) return;
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
            fuente.dopplerLevel = 0f;
            canales.Add(fuente);
        }
        fuente.clip = clip;
        fuente.pitch = tomaOriginal || variante > 0 ? 1f : .978f + .044f * (float)variacion.NextDouble();
        float ganancia = tomaOriginal ? nivel : nivel * (.94f + .06f*(float)variacion.NextDouble());
        baseCanal[fuente] = ganancia;
        fuente.volume = Mathf.Clamp01(AjustesAudio.EscalarVolumenSfx(ganancia));
        siguiente[ruta] = ahora + intervalo;
        fin[fuente] = ahora + clip.length / fuente.pitch;
        fuente.Play();
    }

    private readonly Dictionary<AudioSource,double> fin = new Dictionary<AudioSource,double>();
    private readonly Dictionary<AudioSource,float> baseCanal = new Dictionary<AudioSource,float>();
}

