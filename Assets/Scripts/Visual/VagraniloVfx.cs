using System;
using System.Threading.Tasks;
using UnityEngine;

// Los arcos y los colmillos se dibujan de perfil en el plano del combate.
internal sealed class VagraniloVfx : MonoBehaviour
{
    internal const float Salida = .76f;
    static readonly Color Marfil = new Color(1f, .91f, .7f);
    static readonly Color Onda = new Color(.62f, .86f, .87f);
    static readonly Color Sangre = new Color(.86f, .095f, .11f);
    static readonly Color Granate = new Color(.32f, .025f, .04f);
    static Sprite arco, colmillo;
    SpriteRenderer[] trazos;
    Action<float> dibujar;
    float tiempo, duracion;
    bool tiempoReal;

    // Pincel afilado con borde de tinta, vientre cálido y filo claro.
    static Sprite Pincel(bool diente)
    {
        var pincel = diente ? colmillo : arco;
        if (pincel) return pincel;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (y + .5f) / n, v = 2f * u - 1f;
            float centro = diente ? .36f + .38f * u * u : .57f - .38f * v * v;
            float radio = diente ? .24f * (1f - u) * Mathf.Min(1f, u * 17f) : .072f * (1f - v * v);
            float dx = (x + .5f) / n - centro;
            float borde = (radio - Mathf.Abs(dx)) * n;
            // Doble filo de aire con un eco interrumpido a sotavento.
            if (!diente && v > -.77f && v < .62f && Mathf.Abs(v+.14f) > .065f)
                borde = Mathf.Max(borde, (.023f * (1f-v*v) - Mathf.Abs(dx + .13f + .04f*v)) * n);
            float luz = Mathf.Lerp(.13f, dx > 0f ? 1f : .7f, Mathf.Clamp01(borde - .35f));
            tex.SetPixel(x, y, new Color(luz, luz, luz, Mathf.Clamp01(borde + .6f)));
        }
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * .5f, n, 0, SpriteMeshType.FullRect);
        if (diente) colmillo = sprite; else arco = sprite;
        return sprite;
    }

    static VagraniloVfx Crear(string nombre, int cantidad, float segundos, Sprite pincel)
    {
        var fx = new GameObject(nombre).AddComponent<VagraniloVfx>();
        fx.duracion = segundos;
        fx.trazos = new SpriteRenderer[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            var sr = new GameObject("Trazo").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(fx.transform, false);
            sr.sprite = pincel;
            sr.color = Color.clear;
            fx.trazos[i] = sr;
        }
        GulekGulVfx.AlFrente(fx.gameObject);
        return fx;
    }

    void Trazo(int i, Vector3 centro, float grados, float ancho, float alto, Color tinta, float alpha)
    {
        var sr = trazos[i];
        sr.transform.SetPositionAndRotation(centro, Quaternion.Euler(0, 0, grados));
        sr.transform.localScale = new Vector3(ancho, alto, 1f) * VfxKit.Cas;
        tinta.a = Mathf.Clamp01(alpha);
        sr.color = tinta;
    }

    void LateUpdate()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.PausaCombateActiva) return;
        tiempo += tiempoReal ? Time.unscaledDeltaTime : Time.deltaTime;
        if (tiempo >= duracion && !tiempoReal) { Destroy(gameObject); return; }
        dibujar?.Invoke(Mathf.Clamp01(tiempo / duracion));
    }

    static Vector3 Boca(Unidad u) => SecuenciaNPC.De(u)?.BocaVagranilo() ?? VfxKit.Pecho(u, .74f);
    static Vector3 Cabeza(Unidad u) => VfxKit.Pecho(u, .81f);
    static float Angulo(Vector3 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

    internal static async Task ChirridoAsync(Unidad emisor, Unidad[] blancos, int ms, Func<bool> vigente)
    {
        var secuencia = SecuenciaNPC.De(emisor);
        int token = secuencia?.PrepararContacto("Chirrido", ms * .001f) ?? 0;
        VagraniloVfx fx = null;
        try
        {
            fx = PrepararOnda(emisor, blancos, ms * .001f);
            await BattleManager.DelayCombateAsync(ms);
            bool aplicar = emisor && vigente();
            secuencia?.ResolverContacto(token, aplicar);
            if (fx && aplicar) fx.dibujar(1f);
        }
        finally
        {
            secuencia?.ResolverContacto(token, false);
            if (fx) Destroy(fx.gameObject);
        }
    }

    internal static VagraniloVfx PrepararOnda(Unidad emisor, Unidad[] blancos, float segundos)
    {
        bool mayor = emisor.TryGetComponent(out IAChirridoMayor _);
        var fx = Crear("Chirrido", 3 + blancos.Length, segundos, Pincel(false));
        fx.tiempoReal = true;
        float cas = VfxKit.Cas;
        fx.dibujar = t =>
        {
            if (!emisor || emisor.HP_actual <= 0 || emisor.TurnoInterrumpidoPorDerribo)
            {
                Destroy(fx.gameObject);
                return;
            }
            Vector3 origen = Boca(emisor), centro = Vector3.zero;
            int vivos = 0;
            foreach (var u in blancos)
                if (u && u.HP_actual > 0) { centro += Cabeza(u); vivos++; }
            if (vivos == 0) { Destroy(fx.gameObject); return; }
            centro /= vivos;
            float angulo = Angulo(centro - origen);
            Vector3 eje = Quaternion.Euler(0, 0, angulo) * Vector3.right;
            float avance = Mathf.InverseLerp(Salida, 1f, t);
            for (int i = 0; i < 3; i++)
            {
                if (t < Salida)
                {
                    float aire = Mathf.Repeat(t / Salida * (mayor ? 3f : 2f) + i / 3f, 1f);
                    float r = Mathf.Lerp(mayor ? .62f : .39f, .045f, aire);
                    fx.Trazo(i, origen + eje * (cas * r), angulo, -r * .88f, r * 1.32f, Onda,
                        Mathf.Sin(aire * Mathf.PI) * Mathf.Clamp01(t * 7f) * .86f);
                }
                else
                {
                    float p = Mathf.Clamp01(avance * (1f + i * .18f) - i * .18f);
                    float h = Mathf.Lerp(.19f, mayor ? 1.28f : .69f, p);
                    fx.Trazo(i, Vector3.Lerp(origen, centro, p), angulo, h * .55f, h,
                        i == 0 ? Marfil : Onda, (1f - .18f * i) * (1f - p * p * p));
                }
            }
            // Al abrirse el frente, el último eco de cada trayectoria apunta a su receptor.
            float eco = Mathf.InverseLerp(.44f, 1f, avance);
            for (int i = 0; i < blancos.Length; i++)
            {
                var u = blancos[i];
                if (!u || u.HP_actual <= 0) { fx.trazos[3+i].color = Color.clear; continue; }
                var destino = Cabeza(u);
                var punto = Vector3.Lerp(origen, Vector3.Lerp(centro, destino, eco), avance);
                fx.Trazo(3+i, punto, Angulo(destino-origen), .19f, .39f, Marfil, .92f * eco);
            }
        };
        return fx;
    }

    internal static void Resonancia(Unidad objetivo, bool afectado)
    {
        var cabeza = Cabeza(objetivo);
        var fx = Crear("Eco", 2, afectado ? .39f : .21f, Pincel(false));
        fx.dibujar = t =>
        {
            float r = afectado ? .13f + .035f * Mathf.Sin(12f * t) : .11f + .19f * t;
            for (int i = 0; i < 2; i++)
            {
                int lado = i == 0 ? -1 : 1;
                fx.Trazo(i, cabeza + Vector3.right * (lado * r * VfxKit.Cas), 0,
                    lado * (afectado ? -.18f : .13f), .32f, afectado ? Marfil : Onda, (1f-t) * (afectado ? 1f : .62f));
            }
        };
        fx.dibujar(0);
        if (afectado) VfxKit.Destello(cabeza, Marfil, .05f, .35f, .18f, .46f);
    }

    static Vector3 Contacto(Unidad atacante, Unidad victima)
    {
        var torso = VfxKit.Pecho(victima, .49f);
        var haciaBoca = Boca(atacante) - torso;
        return torso + Vector3.ClampMagnitude(haciaBoca * .68f, VfxKit.Cas * .105f);
    }

    internal static void Morder(Unidad atacante, Unidad objetivo, int resultado)
    {
        bool mayor = atacante.TryGetComponent(out IAMordidaVagraniloMayor _);
        var centro = VfxKit.Pecho(objetivo, .61f);
        float cas = VfxKit.Cas;
        float frente = VfxKit.Frente(atacante);
        if (resultado <= 0)
        {
            var aire = Crear("Mordida al aire", 2, .19f, Pincel(false));
            aire.dibujar = t =>
            {
                for (int i = 0; i < 2; i++)
                    aire.Trazo(i, centro + new Vector3(frente * (.21f + t * .21f + i * .067f), .14f-t*.09f, 0) * cas,
                        -frente * 17f, frente * .13f, .24f, Marfil, (1f-t)*.63f);
            };
            return;
        }
        centro = Contacto(atacante, objetivo);
        int dientes = mayor ? 3 : 2;
        float k = (mayor ? .69f : .54f) * (resultado == 1 ? .7f : resultado == 3 ? 1.16f : 1f);
        var fx = Crear("Mordida", dientes * 2, .24f, Pincel(true));
        fx.dibujar = t =>
        {
            float cierre = Mathf.SmoothStep(0, 1, t / .26f);
            for (int i = 0; i < dientes * 2; i++)
            {
                float d = i % dientes - (dientes - 1) * .5f;
                int lado = i < dientes ? -1 : 1;
                float h = (d == 0 ? .095f : .146f) * k;
                var delta = new Vector3((d * .102f + (lado < 0 ? .021f : 0)) * k,
                    lado * (h * .47f + .094f * k * (1f-cierre)), 0);
                fx.Trazo(i, centro + delta * cas, d * lado * 12f, frente * h, -lado * h, Marfil, 1f-t*t);
            }
        };
        fx.dibujar(0);
        VfxKit.Destello(centro, Sangre, .09f, .37f*k, .19f, .54f);
        VfxKit.Rafaga(centro, Sangre, Granate, resultado == 3 ? 10 : resultado == 1 ? 2 : 6,
            new VfxKit.Particulas { radio=.04f, velMin=.3f, velMax=.92f*k, gravedad=1.3f,
                tamMin=.017f, tamMax=.043f, vidaMin=.16f, vidaMax=.35f }, .04f);
    }

    internal static void Romper(Obstaculo obstaculo)
    {
        var centro = obstaculo.transform.position + Vector3.up * (.27f * VfxKit.Cas);
        VfxKit.Rafaga(centro, Marfil, new Color(.36f,.25f,.17f), 7, new VfxKit.Particulas
            { radio=.09f, velMin=.4f, velMax=1.1f, gravedad=1.6f, vidaMin=.16f, vidaMax=.34f });
    }

    internal static void Absorber(Unidad victima, Unidad mayor)
    {
        Vector3 origen = Contacto(mayor, victima);
        var fx = Crear("Sangre contaminada", 3, .42f, VfxKit.ObtenerSpriteLinea());
        fx.dibujar = t =>
        {
            if (!mayor || mayor.HP_actual <= 0) { Destroy(fx.gameObject); return; }
            Vector3 fin = Boca(mayor);
            for (int i = 0; i < 3; i++)
            {
                float p = Mathf.InverseLerp(i * .11f, .78f + i * .11f, t);
                float arco = Mathf.Sin(Mathf.PI * p);
                float altura = VfxKit.Cas * (.064f + i * .034f);
                Vector3 punto = Vector3.Lerp(origen, fin, p) + Vector3.up * (altura * arco);
                Vector3 tangente = fin - origen + Vector3.up * (altura * Mathf.PI * Mathf.Cos(Mathf.PI * p));
                fx.Trazo(i, punto, Angulo(tangente), .098f, .31f, Sangre, arco);
            }
        };
        VfxKit.Destello(VfxKit.Pecho(mayor,.55f), new Color(.57f,.74f,.38f), .06f,.37f,.23f,.48f,.34f);
    }
}
