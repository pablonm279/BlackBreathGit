using System.Collections.Generic;
using UnityEngine;

public sealed partial class AmbienteNedukazal
{
    const float FrecuenciaDesprendimientos = .80f;
    // Todo queda en coordenadas del terreno, incluso cuando se desplaza la cámara.
    sealed class Derrumbe
    {
        public readonly System.Random azar;
        public readonly List<Roca> rocas = new();
        public readonly List<Mota> polvo = new(256);
        public Mesh piedras, sombras, nubes;
        public Material aire;
        public AudioSource impactos;
        public float temblor, lluvia, reloj;
        public bool activo, enVuelo;

        public Derrumbe(int semilla) => azar = new System.Random(semilla);
        public float Entre(float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());
    }

    sealed class Roca
    {
        public readonly Vector3[] forma = new Vector3[12];
        public Vector3 suelo, deriva, eje;
        public Quaternion asiento;
        public float radio, altura, inicio, caida, rebote, vueltas, tono;
        public bool impacto;
    }

    struct Mota
    {
        public Vector3 origen, viaje;
        public float inicio, vida, ancho, alto, opacidad, fase;
        public bool golpe, grano;
    }

    Derrumbe derrumbe;

    void ActualizarDerrumbe(Camera vista, CampaignManager campania, float dt)
    {
        if (dt <= 0 || !campania.scAtributosZona || campania.scAtributosZona.ID != 3 ||
            !vista.TryGetComponent<EdgePanCameraZ>(out _)) return;

        bool activoAhora = campania.intTipoClima == CampaignManager.ClimaDerrumbe;
        if (derrumbe == null)
        {
            if (!activoAhora) return;
            derrumbe = new Derrumbe(mapa.GetReliefSeed() ^ 17379);
            derrumbe.aire = Crear("Derrumbe", "Losas", 0);
            var audio = ciudad.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            audio.clip = Resources.Load<AudioClip>("rocahit");
            if (audio.clip) audio.clip.LoadAudioData();
            derrumbe.impactos = audio;
        }
        var d = derrumbe;
        if (activoAhora && !d.activo)
        {
            d.temblor = d.Entre(4, 7) / FrecuenciaDesprendimientos;
            d.lluvia = 0;
        }
        d.activo = activoAhora;
        // Al despejar, terminar la caída en curso y conservar el pedregal hasta regenerar la zona.
        if (!d.activo && !d.enVuelo && d.polvo.Count == 0) return;
        d.reloj += dt;
        if (d.activo && (d.lluvia -= dt) <= 0)
        {
            if (PuntoDeCaida(vista, false, out var sitio))
                SoltarPolvo(sitio, d.Entre(4.8f, 7.6f), 0, 16);
            d.lluvia = d.Entre(1.5f, 3.3f);
        }
        if (d.activo && (d.temblor -= dt) <= 0)
        {
            int cantidad = d.azar.Next(2, 5);
            for (int i = 0; i < cantidad; i++)
            {
                if (!PuntoDeCaida(vista, true, out var sitio)) continue;
                float demora = .08f + i * d.Entre(.13f, .32f);
                Desprender(sitio, i == 0 ? d.Entre(.24f, .34f) : d.Entre(.12f, .22f), demora);
            }
            if (d.enVuelo)
            {
                // La sacudida respeta Reducir movimiento. Su semilla visual no debe alterar las tiradas.
                var estado = Random.state;
                SacudidaCamaraCampania.Sacudir(.052f, .78f);
                Random.state = estado;
                d.temblor = d.Entre(19, 34) / FrecuenciaDesprendimientos;
            }
            else d.temblor = 2;
        }
        if (d.enVuelo) AnimarRocas();
        if (d.polvo.Count > 0) AnimarPolvo(vista);
    }

    bool PuntoDeCaida(Camera vista, bool piedra, out Vector3 punto)
    {
        var d = derrumbe;
        var plano = new Plane(Vector3.up, area.center);
        for (int i = 0; i < 24; i++)
        {
            var rayo = vista.ViewportPointToRay(new Vector3(d.Entre(.12f, .88f), d.Entre(.19f, .67f), 0));
            if (!plano.Raycast(rayo, out float distancia)) continue;
            var p = rayo.GetPoint(distancia);
            if (Mathf.Abs(p.x - area.center.x) > area.extents.x - .6f ||
                Mathf.Abs(p.z - area.center.z) > area.extents.z - .6f) continue;
            if (piedra && !Libre(p, .36f)) continue;
            punto = Suelo(p);
            if (!piedra) return true;
            bool ocupado = false;
            foreach (var otra in d.rocas)
            {
                if ((punto - otra.suelo).sqrMagnitude < .65f) { ocupado = true; break; }
            }
            if (!ocupado) return true;
        }
        punto = default;
        return false;
    }

    void Desprender(Vector3 sitio, float radio, float demora)
    {
        var d = derrumbe;
        mapa.TrySampleSurface(sitio, out _, out var normal);
        float altura = d.Entre(6.5f, 9.5f);
        var roca = new Roca {
            suelo = sitio, radio = radio, altura = altura, inicio = d.reloj + demora,
            caida = Mathf.Sqrt(2 * altura / 24), rebote = d.Entre(.24f, .37f),
            deriva = new Vector3(d.Entre(-.48f, .48f), 0, d.Entre(-.32f, .32f)),
            eje = new Vector3(d.Entre(-1, 1), .35f, d.Entre(-1, 1)).normalized,
            asiento = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, d.Entre(0, 360), 0),
            vueltas = d.Entre(230, 520), tono = d.Entre(1.08f, 1.55f)
        };
        // Dos coronas irregulares, corte inclinado y base plana para asentar en la pendiente.
        float alto = d.Entre(.65f, 1.13f);
        for (int j = 0; j < 6; j++)
        {
            float angulo = j * Mathf.PI / 3 + d.Entre(-.18f, .18f);
            var borde = new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo) * .81f) * d.Entre(.83f, 1.18f);
            roca.forma[j] = (borde - Vector3.up * .47f) * radio;
            roca.forma[j + 6] = (borde * d.Entre(.5f, .81f) +
                new Vector3(.15f, alto - .47f + .25f * borde.x + d.Entre(-.13f, .13f), -.08f)) * radio;
        }
        d.rocas.Add(roca);
        d.enVuelo = true;
        SoltarPolvo(sitio, altura, demora, 26);
    }

    void AnimarRocas()
    {
        var d = derrumbe;
        d.enVuelo = false;
        float radioImpacto = 0;
        foreach (var r in d.rocas)
        {
            float t = d.reloj - r.inicio;
            float despues = t - r.caida;
            if (despues < r.rebote * 1.42f) d.enVuelo = true;
            if (t < 0) continue;
            if (!r.impacto && despues >= 0)
            {
                r.impacto = true;
                radioImpacto = Mathf.Max(radioImpacto, r.radio);
                SoltarPolvo(r.suelo - r.deriva * .28f, 0, 0, 24);
            }

            float u = Mathf.Clamp01(t / r.caida);
            float v = Mathf.Clamp01(despues / r.rebote);
            float w = Mathf.Clamp01((despues - r.rebote) / (r.rebote * .42f));
            float salto = r.rebote * r.rebote * 12 * (v * (1 - v) + .1764f * w * (1 - w));
            float y = r.altura * (1 - u * u) + salto;
            float recorrido = .72f * u + .22f * v + .06f * w;
            var giro = Quaternion.AngleAxis((recorrido - 1) * r.vueltas, r.eje) * r.asiento;
            var centro = r.suelo + Vector3.up * (y + .40f * r.radio) + r.deriva * (recorrido - 1);
            int k = vertices.Count;
            foreach (var p in r.forma)
            {
                vertices.Add(centro + giro * p);
                datos.Add(new Vector4(0, r.tono, 0, 0));
            }
            for (int j = 0; j < 6; j++)
            {
                int a = k + j, b = k + (j + 1) % 6;
                Tri(a, a + 6, b); Tri(b, a + 6, b + 6);
                if (j > 0 && j < 5) { Tri(k, a, b); Tri(k + 6, b + 6, a + 6); }
            }
        }
        // Un único golpe si varias piedras tocan suelo en el mismo fotograma.
        if (radioImpacto > 0 && d.impactos.clip && d.impactos.isActiveAndEnabled)
        {
            float volumen = Mathf.Lerp(.23f, .65f, Mathf.InverseLerp(.12f, .34f, radioImpacto));
            d.impactos.PlayOneShot(d.impactos.clip, AjustesAudio.EscalarVolumenSfx(volumen));
        }
        d.piedras = ActualizarMalla(d.piedras, "Derrumbe • escombros", maciza);
        foreach (var r in d.rocas)
        {
            float fuerza = Mathf.SmoothStep(0, 1, (d.reloj - r.inicio - r.caida + .23f) / .23f);
            if (fuerza <= 0) continue;
            var eje = r.asiento;
            float ancho = r.radio * (2.5f - fuerza * .65f);
            VeloDerrumbe(r.suelo + eje * Vector3.up * .016f, eje * Vector3.right * ancho,
                eje * Vector3.forward * ancho * .84f, new Vector4(-1, fuerza * .8f, 0, 0));
        }
        d.sombras = ActualizarMalla(d.sombras, "Derrumbe • sombras", d.aire);
    }


    void SoltarPolvo(Vector3 sitio, float altura, float demora, int cantidad)
    {
        var d = derrumbe;
        bool golpe = altura == 0;
        for (int i = 0; i < cantidad; i++)
        {
            bool grano = i % 3 != 0;
            float angulo = d.Entre(0, 6.2832f);
            var radial = new Vector3(Mathf.Sin(angulo), 0, Mathf.Cos(angulo));
            float ancho = grano ? d.Entre(.011f, .029f) : d.Entre(.23f, .54f);
            float vida = golpe ? d.Entre(.52f, 1.28f) : d.Entre(2.1f, 4.3f);
            d.polvo.Add(new Mota {
                golpe = golpe, grano = grano, fase = angulo,
                inicio = d.reloj + demora + d.Entre(0, golpe ? .09f : .64f),
                vida = grano ? vida * .64f : vida,
                origen = sitio + radial * d.Entre(.02f, golpe ? .14f : .42f) + Vector3.up * (altura + .055f),
                viaje = radial * d.Entre(.21f, golpe ? .93f : .48f) +
                    Vector3.up * (golpe ? d.Entre(.13f, .43f) : -altura),
                ancho = ancho, alto = ancho * (golpe ? .77f : grano ? 1.78f : 1.68f),
                opacidad = grano ? d.Entre(.38f, .8f) : d.Entre(.13f, .29f)
            });
        }
    }

    void AnimarPolvo(Camera vista)
    {
        var d = derrumbe;
        var derecha = vista.transform.right;
        var arriba = vista.transform.up;
        for (int i = d.polvo.Count - 1; i >= 0; i--)
        {
            var m = d.polvo[i];
            float t = (d.reloj - m.inicio) / m.vida;
            if (t < 0) continue;
            if (t >= 1) { d.polvo.RemoveAt(i); continue; }
            float avance = m.golpe ? t * (2 - t) : t * (.58f + .42f * t);
            var p = m.origen + m.viaje * avance;
            if (m.golpe && m.grano) p.y = m.origen.y + 4 * m.viaje.y * t * (1 - t);
            if (!m.golpe) p.x += .16f * Mathf.Sin(m.fase + t * 6);
            float fuerza = Mathf.SmoothStep(0, 1, t * 9) * Mathf.SmoothStep(1, 0, (t - .53f) / .47f);
            float escala = m.grano ? 1 : m.golpe ? .38f + 1.45f * avance : .66f + .88f * t;
            VeloDerrumbe(p, derecha * (m.ancho * escala), arriba * (m.alto * escala),
                new Vector4(m.grano ? 1 : 0, m.opacidad * fuerza, m.fase, t));
        }
        d.nubes = ActualizarMalla(d.nubes, "Derrumbe • polvo de bóveda", d.aire);
    }

    void VeloDerrumbe(Vector3 p, Vector3 x, Vector3 y, Vector4 parametros)
    {
        int k = vertices.Count;
        for (int j = 0; j < 4; j++)
        {
            var esquina = new Vector2((j % 2) * 2 - 1, (j / 2) * 2 - 1);
            vertices.Add(p + x * esquina.x + y * esquina.y);
            uv.Add(esquina);
            datos.Add(parametros);
        }
        Tri(k, k + 2, k + 1);
        Tri(k + 1, k + 2, k + 3);
    }
}
