using UnityEngine;
using static UnityEngine.Mathf;

[DisallowMultipleComponent]
public sealed class BarreraIntemperieVfx : MonoBehaviour
{
    const int Sectores = 64;
    // Más muestras en el borde para dibujar un filo fino con halo a ambos lados.
    static readonly float[] Radios = {
        0, .08f, .16f, .24f, .32f, .40f, .48f, .56f, .64f, .72f,
        .80f, .87f, .92f, .95f, .965f, .98f, 1
    };
    static readonly Color Indigo = new Color(.26f, .37f, 1);
    static readonly Color Turquesa = new Color(.19f, .94f, .94f);
    static readonly Color Hielo = new Color(.88f, 1, .98f);

    Renderer caballo;
    Mesh campo;
    Material energia;
    Color32[] colores;
    float intensidad, tiempo, proximaConsulta;
    bool activa;

    void Awake()
    {
        foreach (var parte in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (parte.name == "horse_model") { caballo = parte; break; }
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= proximaConsulta)
        {
            activa = BarreraIntemperie.Activa;
            proximaConsulta = Time.unscaledTime + .15f;
        }

        intensidad = MoveTowards(intensidad, activa ? 1 : 0, Time.unscaledDeltaTime * 2);
        if (intensidad <= 0) { tiempo = 0; return; }
        // El viaje subterráneo oculta los renderers sin desactivar el carro.
        if (caballo && (!caballo.enabled || !caballo.gameObject.activeInHierarchy || caballo.forceRenderingOff))
            return;

        if (!campo && !CrearCampo()) return;
        tiempo += Time.deltaTime;
        Iluminar();
        // Dibujar sin sumar un renderer a los límites que usa el convoy para los túneles.
        Graphics.DrawMesh(campo, transform.localToWorldMatrix, energia, gameObject.layer,
            null, 0, null, UnityEngine.Rendering.ShadowCastingMode.Off, false,
            null, UnityEngine.Rendering.LightProbeUsage.Off);
    }

    bool CrearCampo()
    {
        var shader = ShaderCache.Find("Sprites/Default") ?? ShaderCache.Find("UI/Default");
        if (!shader) { enabled = false; return false; }
        energia = new Material(shader) { name = "Barrera del Canalizador", mainTexture = Texture2D.whiteTexture };

        var puntos = new Vector3[Radios.Length * Sectores];
        colores = new Color32[puntos.Length];
        var indices = new int[(Radios.Length - 1) * Sectores * 6];
        int k = 0;
        for (int i = 0; i < Radios.Length; i++)
        {
            // Casquete convexo en +Z local. Los ojos del caballo están en (0, 4.23, 2.23).
            float arco = Radios[i] * 1.24f;
            float radio = Sin(arco);
            for (int j = 0; j < Sectores; j++)
            {
                float a = j * 2 * PI / Sectores;
                int v = i * Sectores + j;
                puntos[v] = new Vector3(4.4f * radio * Cos(a), 2.95f + 2.95f * radio * Sin(a),
                    .7f + 4.65f * Cos(arco));
                if (i == 0) continue;
                int siguiente = i * Sectores + (j + 1) % Sectores;
                indices[k++] = v - Sectores;
                indices[k++] = v;
                indices[k++] = siguiente;
                indices[k++] = siguiente;
                indices[k++] = siguiente - Sectores;
                indices[k++] = v - Sectores;
            }
        }
        campo = new Mesh { name = "Barrera contra la Intemperie" };
        campo.MarkDynamic();
        campo.vertices = puntos;
        campo.triangles = indices;
        return true;
    }

    void Iluminar()
    {
        float fase = Repeat(tiempo / 3.6f, 1);
        float pulso = Sin(PI * fase);
        float brillo = SmoothStep(0, 1, intensidad) * (.9f + .1f * Cos(tiempo * 1.7f));
        for (int j = 0; j < Sectores; j++)
        {
            float a = j * 2 * PI / Sectores;
            float luz = .5f + .5f * Cos(2 * a - tiempo * 1.45f);
            float destello = luz * luz * luz * luz;
            float altura = Sin(a);
            for (int i = 0; i < Radios.Length; i++)
            {
                float r = Radios[i];
                float onda = pulso * Clamp01(1 - Abs(r - fase) / .14f);
                float filo = Clamp01(1 - Abs(r - .965f) / .025f);
                float halo = Clamp01(1 - Abs(r - .95f) / .10f);
                Color tono = Color.Lerp(Indigo, Turquesa, .55f + r * (.25f * altura + .2f * luz));
                tono = Color.Lerp(tono, Hielo, filo * (.38f + .55f * destello) + .35f * onda);
                float velo = .043f + .068f * onda + .075f * halo;
                tono.a = brillo * Clamp01((1 - r) * 24) * Clamp01(1.35f + altura * r)
                    * (velo + filo * (.15f + .32f * destello));
                colores[i * Sectores + j] = tono;
            }
        }
        campo.colors32 = colores;
    }

    void OnDestroy()
    {
        if (campo) Destroy(campo);
        if (energia) Destroy(energia);
    }
}
