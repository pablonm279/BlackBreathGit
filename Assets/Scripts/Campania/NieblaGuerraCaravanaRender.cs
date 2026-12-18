using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Paso de cámara que aplica la máscara mundial de niebla después de renderizar
/// el mapa. La UI Overlay se dibuja luego y no queda contaminada.
/// Los marcadores de nodos y el Aliento Negro se dibujan antes en capas aparte
/// para que la niebla no los cubra.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class NieblaGuerraCaravanaRender : MonoBehaviour
{
    const CameraEvent EventoMascara = CameraEvent.AfterForwardAlpha;

    static readonly int IdMatrizVistaProyeccionInversa =
        Shader.PropertyToID("_InverseViewProjection");
    static readonly int IdMascaraSobreNiebla =
        Shader.PropertyToID("_MascaraSobreNiebla");
    static readonly int IdAlientoSobreNiebla =
        Shader.PropertyToID("_AlientoSobreNiebla");
    static readonly int IdCapasSobreNiebla =
        Shader.PropertyToID("_CapasSobreNiebla");
    static readonly int IdMascaraNieblaTexel =
        Shader.PropertyToID("_MascaraNieblaTexel");

    NieblaGuerraCaravana controlador;
    Material material;
    Material materialMascara;
    RenderTexture mascara;
    RenderTexture capaAliento;
    CommandBuffer comandos;
    Camera camara;

    public void Configurar(NieblaGuerraCaravana nuevoControlador, Material nuevoMaterial)
    {
        controlador = nuevoControlador;
        material = nuevoMaterial;
        if (camara == null)
        {
            camara = GetComponent<Camera>();
        }

        if (camara != null)
        {
            camara.depthTextureMode |= DepthTextureMode.Depth;
        }
    }

    bool PuedeAplicarNiebla()
    {
        return controlador != null && material != null
            && controlador.PuedeRenderizarNiebla && camara != null;
    }

    void OnPreRender()
    {
        if (comandos != null)
        {
            comandos.Clear();
        }

        if (!enabled || !PuedeAplicarNiebla() || !PrepararMascara())
        {
            return;
        }

        comandos.SetGlobalVector(IdMascaraNieblaTexel,
            new Vector4(1f / mascara.width, 1f / mascara.height, 0f, 0f));
        comandos.SetRenderTarget(capaAliento);
        comandos.ClearRenderTarget(false, true, Color.clear);
        // En calidad Baja el Aliento no se dibuja por segunda vez: la niebla lo cubre como al resto.
        if (ConCapaAliento) AlientoNegroVolumenRuntime.DibujarCapa(comandos, camara);
        comandos.SetRenderTarget(mascara);
        comandos.ClearRenderTarget(false, true, Color.clear);
        NodoVisualRework.DibujarSiluetas(comandos, materialMascara);
    }

    bool PrepararMascara()
    {
        if (materialMascara == null)
        {
            Shader shader = Resources.Load<Shader>("NieblaGuerraMascara");
            if (shader == null)
            {
                return false;
            }

            materialMascara = new Material(shader) { hideFlags = HideFlags.DontSave };
        }

        if (comandos == null)
        {
            comandos = new CommandBuffer { name = "Mascara sobre la niebla de guerra" };
            camara.AddCommandBuffer(EventoMascara, comandos);
        }

        // Media resolución: el Aliento es una nube blanda y costosa de dibujar.
        int ancho = Mathf.Max(1, camara.pixelWidth / 2);
        int alto = Mathf.Max(1, camara.pixelHeight / 2);
        // Sin capa de Aliento queda un píxel vacío para que la mezcla de niebla no cambie.
        // El compositor resta la misma capa RGB de la escena. Dos rejillas
        // de profundidad distintas producen un borde pulsante sobre arboles
        // y adornos. El mundo usa la rejilla de la vista; el original no cambia.
        bool alineado = ConCapaAliento && AlientoNegroVolumenRuntime.HayVolumenMundoPara(camara);
        int anchoAliento = !ConCapaAliento ? 1 : alineado ? Mathf.Max(1, camara.scaledPixelWidth) : ancho;
        int altoAliento = !ConCapaAliento ? 1 : alineado ? Mathf.Max(1, camara.scaledPixelHeight) : alto;
        if (mascara == null || mascara.width != ancho || mascara.height != alto
            || capaAliento == null || capaAliento.width != anchoAliento
            || capaAliento.height != altoAliento)
        {
            LiberarCapas();
            mascara = CrearCapa("Marcadores sobre la niebla", ancho, alto,
                RenderTextureFormat.ARGB32);
            capaAliento = CrearCapa("Aliento sobre la niebla", anchoAliento, altoAliento,
                RenderTextureFormat.ARGBHalf);
        }

        capaAliento.filterMode = alineado ? FilterMode.Point : FilterMode.Bilinear;
        return true;
    }

    static bool ConCapaAliento => !GraphicsQuality.Current.IsLow;

    static RenderTexture CrearCapa(string nombre, int ancho, int alto,
        RenderTextureFormat formato)
    {
        return new RenderTexture(ancho, alto, 0, formato, RenderTextureReadWrite.Linear)
        {
            name = nombre,
            hideFlags = HideFlags.DontSave
        };
    }

    void OnRenderImage(RenderTexture origen, RenderTexture destino)
    {
        if (!PuedeAplicarNiebla())
        {
            Graphics.Blit(origen, destino);
            return;
        }

        Matrix4x4 proyeccionGpu = GL.GetGPUProjectionMatrix(
            camara.projectionMatrix,
            true);
        Matrix4x4 vistaProyeccion = proyeccionGpu * camara.worldToCameraMatrix;
        material.SetMatrix(IdMatrizVistaProyeccionInversa, vistaProyeccion.inverse);
        material.SetTexture(IdMascaraSobreNiebla, mascara);
        material.SetTexture(IdAlientoSobreNiebla, capaAliento);
        material.SetFloat(IdCapasSobreNiebla, mascara != null ? 1f : 0f);
        Graphics.Blit(origen, destino, material, 0);
    }

    void OnDisable()
    {
        comandos?.Clear();
    }

    void OnDestroy()
    {
        if (comandos != null)
        {
            if (camara != null)
            {
                camara.RemoveCommandBuffer(EventoMascara, comandos);
            }

            comandos.Release();
        }

        if (materialMascara != null)
        {
            if (Application.isPlaying) Destroy(materialMascara);
            else DestroyImmediate(materialMascara);
        }

        LiberarCapas();
    }

    void LiberarCapas()
    {
        LiberarCapa(ref mascara);
        LiberarCapa(ref capaAliento);
    }

    static void LiberarCapa(ref RenderTexture capa)
    {
        if (capa != null)
        {
            capa.Release();
            if (Application.isPlaying) Destroy(capa);
            else DestroyImmediate(capa);
            capa = null;
        }
    }
}
