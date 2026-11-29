using UnityEngine;

[DisallowMultipleComponent]
public sealed class AudioVientoTormentaNieve : MonoBehaviour
{
    public float VolumenObjetivo { private get; set; }

    AudioSource fuente;
    float volumen;

    void Awake()
    {
        var clip = Resources.Load<AudioClip>("VFX/Viento");
        if (clip == null) return;

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.clip = clip;
        fuente.playOnAwake = false;
        fuente.loop = true;
        fuente.spatialBlend = 0f;
        fuente.pitch = .84f;
        fuente.volume = 0f;
    }

    void LateUpdate()
    {
        if (fuente == null) return;

        volumen = Mathf.MoveTowards(volumen, VolumenObjetivo, Time.unscaledDeltaTime * .42f);
        fuente.volume = AjustesAudio.ObtenerVolumenSfx() > 0f
            ? AjustesAudio.EscalarVolumenSfx(volumen)
            : 0f;

        if (volumen > 0f && !fuente.isPlaying) fuente.Play();
        if (volumen == 0f && fuente.isPlaying) fuente.Stop();
    }

    void OnDisable()
    {
        VolumenObjetivo = 0f;
        volumen = 0f;
        if (fuente == null) return;
        fuente.volume = 0f;
        fuente.Stop();
    }
}
