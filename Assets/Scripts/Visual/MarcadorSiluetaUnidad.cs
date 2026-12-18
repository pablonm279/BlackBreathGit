using UnityEngine;
using UnityEngine.UI;

// Los materiales son compartidos e inmutables, también cuando Mask crea copias de stencil.
internal struct MarcadorSiluetaUnidad
{
    internal enum Seleccion { Ninguna, Hostil, Aliada }
    internal enum Provocacion { Ninguna, Atenuada, Propia, Fuente }
    private enum Estado { Normal, Escondida, Sombreada }
    private static readonly Material[,,] materiales = new Material[3, 3, 4];
    private Image imagen;
    private Material anterior;
    private Material aplicado;

    internal void Actualizar(Image objetivo, Seleccion seleccion, bool escondida, bool sombreada, Provocacion provocacion)
    {
        // El oscurecedor de una acción tiene prioridad temporal sobre el resto.
        Estado estado = sombreada ? Estado.Sombreada : escondida ? Estado.Escondida : Estado.Normal;
        if (sombreada)
        {
            seleccion = Seleccion.Ninguna;
            provocacion = Provocacion.Ninguna;
        }
        if ((escondida && provocacion == Provocacion.Fuente)
            || (objetivo.material && objetivo.material != objetivo.defaultMaterial && objetivo.material != aplicado))
            provocacion = Provocacion.Ninguna;
        if (estado == Estado.Normal && seleccion == Seleccion.Ninguna && provocacion == Provocacion.Ninguna)
        {
            Limpiar();
            return;
        }

        Material material = materiales[(int)estado, (int)seleccion, (int)provocacion];
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>("MarcadorSiluetaUnidad");
            if (shader == null || !shader.isSupported)
            {
                Limpiar();
                return;
            }

            material = new Material(shader) { hideFlags = HideFlags.DontSaveInEditor };
            Color marca = seleccion == Seleccion.Hostil ? new Color(1f, 0.045f, 0.025f)
                : seleccion == Seleccion.Aliada ? new Color(0.045f, 1f, 0.32f) : Color.clear;
            material.SetColor("_Marca", marca);
            material.SetFloat("_Escondida", estado == Estado.Escondida ? 1f : 0f);
            material.SetFloat("_Sombreada", sombreada ? 1f : 0f);
            material.SetFloat("_ProvocacionSombra", provocacion == Provocacion.Atenuada ? .26f
                : provocacion == Provocacion.Propia ? .11f : 0f);
            material.SetFloat("_ProvocadorLuz", provocacion == Provocacion.Fuente ? .36f : 0f);
            materiales[(int)estado, (int)seleccion, (int)provocacion] = material;
        }

        if (imagen == objetivo && aplicado == material && objetivo.material == material) return;
        Limpiar();
        imagen = objetivo;
        anterior = imagen.material == imagen.defaultMaterial ? null : imagen.material;
        aplicado = material;
        imagen.material = material;
    }

    internal void Limpiar()
    {
        if (imagen != null && imagen.material == aplicado)
            imagen.material = anterior;
        imagen = null;
        anterior = null;
        aplicado = null;
    }
}
