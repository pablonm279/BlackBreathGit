using UnityEngine;

// Brasas y humo comparten un sistema y material del kit de habilidades.
internal sealed class KaleTavVFX : MonoBehaviour
{
    internal enum Tipo { Fuerza, Maldicion, Circulo, RitualActivo, MarcaRitual, Aparicion, Cierre, Faro }

    static Sprite runas;
    static readonly Color Rojo = new Color(.74f, .074f, .09f);
    static readonly Color Brasa = new Color(1f, .31f, .19f);
    static readonly Color Ceniza = new Color(.065f, .032f, .045f);
    static readonly Color EscarlataRitual = new Color(1f, .045f, .025f);

    ParticleSystem particulas;
    SpriteRenderer anillo;
    SpriteRenderer halo;
    SpriteRenderer fulgor;
    Unidad unidad;
    Buff fuerzaBuff;
    Buff maldicionBuff;
    Tipo tipo;
    System.Random azar;
    float escala;
    float intensidad;
    float limite;
    float reloj;
    float acumulado;
    float vida;
    float encendidoMarca;
    bool preparado;

    internal static KaleTavVFX Crear(Transform padre, Vector3 posicion, float escala, Tipo tipo, float minimo = 0f)
    {
        int maximo = tipo == Tipo.RitualActivo ? (GraphicsQuality.IsLow ? 36 : 56) : (GraphicsQuality.IsLow ? 20 : 32);
        var sistema = GulekGulVfx.CrearSistema(padre, "VFX ritual Kale'Tav", 4f, maximo);
        sistema.transform.position = posicion;
        var vfx = sistema.gameObject.AddComponent<KaleTavVFX>();
        vfx.Configurar(sistema, escala, tipo, minimo);
        return vfx;
    }

    internal static void Vincular(Buff buff)
    {
        if (buff.RemocionAplicada) return;
        bool maldicion = buff.buffNombre == KaleTavRituales.BuffMaldicionNombre;
        if ((!maldicion && buff.buffNombre != KaleTavRituales.BuffFuerzaNombre)
            || !KaleTavRituales.EstaEnPasoVientoHelado()) return;

        var unidad = buff.GetComponent<Unidad>();
        if (unidad == null) return;
        var aura = unidad.GetComponentInChildren<KaleTavVFX>(true);
        if (aura == null)
        {
            aura = Crear(unidad.transform, unidad.transform.position, VfxKit.Cas * VfxKit.Esc(unidad),
                maldicion ? Tipo.Maldicion : Tipo.Fuerza);
            aura.unidad = unidad;
            GulekGulVfx.AlFrente(aura.gameObject);
        }

        if (maldicion) aura.maldicionBuff = buff;
        else aura.fuerzaBuff = buff;
        aura.ActualizarBuffs();
    }

    // Si coinciden ambos estados, la maldición tiene prioridad visual y el sistema se comparte.
    internal static void Separar(Buff buff)
    {
        if (buff.goVFX == null || !buff.goVFX.TryGetComponent<KaleTavVFX>(out var aura) || aura.unidad == null) return;
        buff.goVFX = null;
        if (aura.maldicionBuff == buff) aura.maldicionBuff = null;
        if (aura.fuerzaBuff == buff) aura.fuerzaBuff = null;
        if (!aura.ActualizarBuffs())
        {
            aura.gameObject.SetActive(false);
            Destroy(aura.gameObject);
        }
    }

    bool ActualizarBuffs()
    {
        if (maldicionBuff != null && !maldicionBuff.RemocionAplicada)
        {
            if (fuerzaBuff != null) fuerzaBuff.goVFX = null;
            maldicionBuff.goVFX = gameObject;
            tipo = Tipo.Maldicion;
            return true;
        }
        if (fuerzaBuff == null || fuerzaBuff.RemocionAplicada) return false;
        fuerzaBuff.goVFX = gameObject;
        tipo = Tipo.Fuerza;
        return true;
    }

    void Configurar(ParticleSystem sistema, float tamano, Tipo efecto, float minimo)
    {
        particulas = sistema;
        azar = new System.Random(GetInstanceID());
        tipo = efecto;
        escala = Mathf.Max(.1f, tamano);
        limite = minimo;
        vida = tipo == Tipo.Aparicion ? .75f : tipo == Tipo.Cierre ? 1.55f : 0f;
        intensidad = Intensidad(KaleTavRituales.FuerzaActual);
        var main = sistema.main;
        main.loop = true;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        sistema.useAutoRandomSeed = false;
        sistema.randomSeed = unchecked((uint)GetInstanceID()) | 1u;
        var shape = sistema.shape;
        shape.enabled = false;

        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .17f), new GradientAlphaKey(.7f, .52f), new GradientAlphaKey(0f, 1f) });
        var color = sistema.colorOverLifetime;
        color.enabled = true;
        color.color = gradient;

        var renderer = sistema.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 8;
        renderer.minParticleSize = 0f;

        if (tipo == Tipo.Circulo || tipo == Tipo.MarcaRitual)
        {
            if (runas == null) runas = Resources.Load<Sprite>("Imagenes/kaletav_circulo_runas");
            anillo = CrearMarca("Runas", runas, 9);
            halo = CrearMarca("Resplandor", PosturaDefensivaVFX.ObtenerSpriteSuave(), 7);
        }

        if (tipo == Tipo.RitualActivo)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.12f;
            renderer.velocityScale = .15f;
        }

        if (tipo == Tipo.Cierre || tipo == Tipo.Aparicion || tipo == Tipo.Faro || tipo == Tipo.RitualActivo)
            fulgor = CrearMarca("Fulgor", PosturaDefensivaVFX.ObtenerSpriteSuave(), 8);

        preparado = true;
        sistema.Play(false);
        if (tipo == Tipo.RitualActivo)
        {
            for (int i = 0; i < 10; i++) EmitirEnergiaRitual(true);
        }
        else if (vida > 0f)
        {
            int cantidad = Mathf.RoundToInt(Mathf.Lerp(5f, tipo == Tipo.Cierre ? 23f : 16f, intensidad));
            for (int i = 0; i < cantidad; i++) Emitir(true, 1f);
        }
    }

    SpriteRenderer CrearMarca(string nombre, Sprite sprite, int orden)
    {
        var marca = new GameObject(nombre);
        marca.transform.SetParent(transform, false);
        marca.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var renderer = marca.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.clear;
        renderer.sortingOrder = orden;
        return renderer;
    }

    internal void EncenderMarca() => encendidoMarca = 1f;

    internal void AlinearMarcaAlSuelo(Vector3 normal)
    {
        Quaternion giro = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(90f, 0f, 0f);
        if (anillo != null) anillo.transform.rotation = giro;
        if (halo != null) halo.transform.rotation = giro;
    }

    internal static float VerticalidadFaro(float presion) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f / 3f, 1f, presion));

    float Intensidad(int fuerza)
    {
        return tipo == Tipo.Faro ? KaleTavCampaniaVisual.PresionVisual
            : Mathf.Max(limite, KaleTavRituales.IntensidadVisual(fuerza));
    }

    void OnEnable()
    {
        KaleTavRituales.AlCambiarFuerza += AlCambiarFuerza;
        if (!preparado) return;
        intensidad = Intensidad(KaleTavRituales.FuerzaActual);
        particulas.Play(false);
    }

    void OnDisable()
    {
        KaleTavRituales.AlCambiarFuerza -= AlCambiarFuerza;
        if (particulas != null) particulas.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void AlCambiarFuerza(int anterior, int nueva)
    {
        // El fundido se hace al leer la Fuerza nueva. En cero se limpian las brasas residuales.
        if (nueva == 0 && limite == 0f && vida == 0f)
        {
            intensidad = 0f;
            particulas.Clear(false);
        }
    }

    void LateUpdate()
    {
        if (tipo == Tipo.Fuerza || tipo == Tipo.Maldicion)
        {
            if (unidad == null || !ActualizarBuffs())
            {
                Destroy(gameObject);
                return;
            }
            // El offset se toma de los pies, y luego acompaña a la unidad durante el movimiento.
            Vector3 pies = VfxKit.Pies(unidad);
            transform.position = new Vector3(unidad.transform.position.x, pies.y, unidad.transform.position.z);
        }

        float dt = Time.deltaTime;
        reloj += dt;
        if (vida > 0f && reloj >= vida)
        {
            Destroy(gameObject);
            return;
        }

        if (vida == 0f)
            intensidad = Mathf.MoveTowards(intensidad, Intensidad(KaleTavRituales.FuerzaActual), dt * 1.65f);

        float pulso = .86f + Mathf.Sin(reloj * 4f + GetInstanceID() * .13f) * (.06f + intensidad * .12f);
        if (tipo == Tipo.RitualActivo)
        {
            AnimarRitualActivo(dt);
            return;
        }

        float t = vida > 0f ? Mathf.Clamp01(reloj / vida) : 0f;
        if (anillo != null)
        {
            const float radio = .98f;
            bool marca = tipo == Tipo.MarcaRitual;
            encendidoMarca = Mathf.MoveTowards(encendidoMarca, 0f, dt * 1.15f);
            float alfa = Mathf.Lerp(.05f, marca ? .78f : .62f, intensidad) * pulso * (1f - t);
            alfa = Mathf.Lerp(alfa, 1f, encendidoMarca);
            MostrarMarca(anillo, radio, Color.Lerp(Rojo, Brasa, Mathf.Max(encendidoMarca, intensidad * .5f)), alfa);
            MostrarMarca(halo, radio * 1.36f, Rojo, alfa * (marca ? .33f : .27f));
        }

        if (fulgor != null)
        {
            bool faro = tipo == Tipo.Faro;
            float vertical = faro ? VerticalidadFaro(intensidad) : 0f;
            float alto = faro ? Mathf.Lerp(.65f, 2.1f, intensidad) + vertical * .18f : Mathf.Lerp(.22f, 1.35f, t);
            float ancho = Mathf.Lerp(.85f, .50f, vertical);
            fulgor.transform.position = transform.position + Vector3.up * (escala * alto * .39f);
            Camera camara = faro ? Camera.main : null;
            Vector3 frente = camara != null ? Vector3.ProjectOnPlane(camara.transform.forward, Vector3.up) : Vector3.zero;
            Quaternion giro = camara != null ? camara.transform.rotation : Quaternion.identity;
            if (frente.sqrMagnitude > .001f && vertical > 0f)
                giro = Quaternion.Slerp(giro, Quaternion.LookRotation(frente, Vector3.up), vertical);
            fulgor.transform.rotation = giro;
            // Mide los ejes del resplandor con la rotación final. La aldea tiene escalas no uniformes.
            Vector3 mundo = transform.lossyScale;
            if (faro)
            {
                fulgor.transform.localScale = Vector3.one;
                mundo = fulgor.transform.lossyScale;
            }
            fulgor.transform.localScale = new Vector3(escala * ancho / Mathf.Max(.001f, Mathf.Abs(mundo.x)),
                escala * alto / Mathf.Max(.001f, Mathf.Abs(mundo.y)), 1f);
            Color colorFulgor = Color.Lerp(Rojo, Brasa, intensidad * .45f);
            colorFulgor.a = pulso * intensidad * .68f * (1f - t);
            fulgor.color = colorFulgor;
        }

        if (vida > 0f || intensidad <= 0f) return;
        float tasa = tipo == Tipo.Faro ? 24f : tipo == Tipo.MarcaRitual ? 5f : tipo == Tipo.Circulo ? 6f : 8f;
        acumulado += dt * tasa * intensidad * intensidad * (GraphicsQuality.IsLow ? .65f : 1f);
        int emitir = Mathf.Min(3, (int)acumulado);
        acumulado -= emitir;
        for (int i = 0; i < emitir; i++) Emitir(false, pulso);
    }

    void AnimarRitualActivo(float dt)
    {
        float pulso = .5f + .5f * Mathf.Sin(reloj * 4.6f);
        var camara = Camera.main;
        Vector3 rumbo = camara != null ? Vector3.ProjectOnPlane(camara.transform.forward, Vector3.up) : Vector3.forward;
        Quaternion giro = rumbo.sqrMagnitude > .001f ? Quaternion.LookRotation(rumbo, Vector3.up) : Quaternion.identity;
        float alto = escala * Mathf.Lerp(.82f, 1.19f, intensidad);
        MostrarEnergiaSuspendida(fulgor, giro, alto * .43f,
            new Vector2(escala * .51f, alto), EscarlataRitual, .15f + pulso * .07f);

        float tasa = Mathf.Lerp(19f, 33f, intensidad) * (GraphicsQuality.IsLow ? .68f : 1f);
        acumulado += dt * tasa;
        int emitir = Mathf.Min(5, (int)acumulado);
        acumulado -= emitir;
        for (int i = 0; i < emitir; i++) EmitirEnergiaRitual(false);
    }

    void MostrarEnergiaSuspendida(SpriteRenderer marca, Quaternion giro, float altura, Vector2 tamaño, Color rojo, float alfa)
    {
        Transform forma = marca.transform;
        forma.SetPositionAndRotation(transform.position + Vector3.up * altura, giro);
        forma.localScale = Vector3.one;
        Vector3 mundo = forma.lossyScale;
        Vector3 baseSprite = marca.sprite.bounds.size;
        forma.localScale = new Vector3(tamaño.x / Mathf.Max(.001f, Mathf.Abs(mundo.x) * baseSprite.x),
            tamaño.y / Mathf.Max(.001f, Mathf.Abs(mundo.y) * baseSprite.y), 1f);
        rojo.a = alfa;
        marca.color = rojo;
    }

    void EmitirEnergiaRitual(bool inicial)
    {
        float angulo = reloj * 2.4f + Entre(-1.05f, 1.05f) + (azar.Next(2) == 0 ? 0f : Mathf.PI);
        Vector3 radial = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
        Vector3 tangente = new Vector3(-radial.z, 0f, radial.x);
        Color tono = Color.Lerp(new Color(1f, .19f, .075f), new Color(1f, .72f, .33f), Entre(0f, .85f));
        tono.a = Entre(.92f, 1f);
        var datos = new ParticleSystem.EmitParams
        {
            position = transform.position + escala * (radial * Entre(.10f, .23f)
                + Vector3.up * (inicial ? Entre(.06f, .27f) : Entre(.035f, .09f))),
            velocity = escala * (tangente * Entre(.10f, .18f) - radial * Entre(.06f, .12f)
                + Vector3.up * Entre(.35f, .60f)),
            startLifetime = Entre(.58f, .96f),
            startSize = escala * Entre(.027f, .05f),
            startColor = tono
        };
        particulas.Emit(datos, 1);
    }

    void MostrarMarca(SpriteRenderer marca, float radio, Color tono, float alfa)
    {
        if (marca.sprite == null) return;
        // Mide los ejes del sprite en el plano de la pendiente con la rotación ya aplicada.
        Quaternion giro = marca.transform.localRotation;
        float ancho = transform.TransformVector(giro * Vector3.right).magnitude * marca.sprite.bounds.size.x;
        float alto = transform.TransformVector(giro * Vector3.up).magnitude * marca.sprite.bounds.size.y;
        float diametro = radio * escala;
        marca.transform.localScale = new Vector3(diametro / Mathf.Max(.001f, ancho),
            diametro / Mathf.Max(.001f, alto), 1f);
        tono.a = alfa;
        marca.color = tono;
    }

    void Emitir(bool rafaga, float pulso)
    {
        bool caen = tipo == Tipo.Maldicion;
        bool humo = azar.NextDouble() < (caen ? .48 : .34);
        bool faro = tipo == Tipo.Faro;
        float vertical = faro ? VerticalidadFaro(intensidad) : 0f;
        float ancho = escala * (faro ? Mathf.Lerp(.19f, .12f, vertical) : .38f);
        float altura = caen ? escala * Entre(.48f, .78f) : 0f;
        float velocidad = faro ? Entre(.65f, 1.65f) * Mathf.Lerp(.72f, 1.5f, intensidad)
            : rafaga ? Entre(.55f, 1.65f) : Entre(.16f, .37f);
        float tamano = escala * (humo ? Entre(.10f, .18f) : Entre(.025f, .06f)) * Mathf.Lerp(.5f, 1.2f, intensidad);
        if (faro) tamano *= 2.5f;
        Color tono = humo ? Ceniza : Color.Lerp(caen ? new Color(.45f, .08f, .115f) : Rojo, Brasa, intensidad * .66f);
        tono.a = Mathf.Lerp(.18f, humo ? .48f : .92f, intensidad) * pulso;
        var datos = new ParticleSystem.EmitParams
        {
            position = transform.position + new Vector3(Entre(-ancho, ancho), altura + escala * .045f, Entre(-ancho, ancho)),
            velocity = escala * new Vector3(Entre(-.13f, .13f) * (1f - vertical * .60f),
                velocidad * (caen ? -.66f : 1f), Entre(-.1f, .1f) * (1f - vertical * .60f)),
            startLifetime = Entre(.46f, humo ? 1.27f : .98f),
            startSize = tamano,
            startColor = tono
        };
        particulas.Emit(datos, 1);
    }

    float Entre(float min, float max) => Mathf.Lerp(min, max, (float)azar.NextDouble());
}
