using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class BrilloGrillasTutorial
{
    // La malla conserva el centro de cada casilla transparente y difumina ambos bordes de la línea.
    private static readonly float[] Radios = { .495f, .48f, .465f, .45f, .435f };
    private static readonly Color32 AzulAliado = new Color32(91, 154, 214, 255);
    private static readonly Color32 RojoEnemigo = new Color32(212, 103, 94, 255);
    private static readonly byte[] Opacidades = { 0, 72, 230, 76, 0 };
    private readonly Lado iluminadoAliado = new Lado();
    private readonly Lado iluminadoEnemigo = new Lado();
    private Material material;

    internal void Mostrar(LadoManager aliado, LadoManager enemigo)
    {
        if (material == null)
        {
            var shader = Resources.Load<Shader>("TablerosIntegrados/Borde");
            if (shader == null || !shader.isSupported)
                return;

            material = new Material(shader) { hideFlags = HideFlags.DontSave };
            material.SetFloat("_UsarColorVertice", 1f);
            material.SetFloat("_DibujarCasilla", 0f);
            material.SetColor("_EmissionColor", Color.black);
            material.renderQueue = (int)RenderQueue.Transparent + 3;
        }

        float pulso = .22f + .025f * Mathf.Sin(Time.unscaledTime * 2.6f);
        material.color = new Color(1f, 1f, 1f, pulso);
        ActualizarLado(iluminadoAliado, aliado, AzulAliado);
        ActualizarLado(iluminadoEnemigo, enemigo, RojoEnemigo);
    }

    internal void Ocultar()
    {
        iluminadoAliado.Ocultar();
        iluminadoEnemigo.Ocultar();
    }

    internal void Liberar()
    {
        iluminadoAliado.Liberar();
        iluminadoEnemigo.Liberar();
        if (material != null) Object.Destroy(material);
    }

    private void ActualizarLado(Lado brillo, LadoManager lado, Color32 color)
    {
        if (lado == null || !lado.gameObject.activeInHierarchy || lado.casillasLado == null || lado.casillasLado.Count == 0)
        {
            brillo.Ocultar();
            return;
        }

        if (brillo.Raiz != null && brillo.Propietario == lado && brillo.Total == lado.casillasLado.Count)
        {
            AlinearConLado(brillo.Raiz.transform, lado.transform);
            brillo.Raiz.SetActive(true);
            return;
        }

        brillo.Liberar();
        var vertices = new List<Vector3>();
        var colores = new List<Color32>();
        var indices = new List<int>();
        int capa = lado.gameObject.layer;
        foreach (Casilla casilla in lado.casillasLado)
        {
            if (casilla == null || !casilla.gameObject.activeInHierarchy ||
                !TutorialCombate.ObtenerPlanoCasilla(casilla, out var plano, out var caja) ||
                caja.size.x < .001f || caja.size.z < .001f)
                continue;

            capa = plano.gameObject.layer;
            AgregarBorde(lado.transform, plano, caja, color, vertices, colores, indices);
        }
        if (indices.Count == 0)
            return;

        var raiz = new GameObject("Brillo tutorial - grilla", typeof(MeshFilter), typeof(MeshRenderer)) { layer = capa };
        AlinearConLado(raiz.transform, lado.transform);
        var malla = new Mesh { name = "Anillos de las casillas", hideFlags = HideFlags.DontSave };
        malla.SetVertices(vertices);
        malla.SetColors(colores);
        malla.SetTriangles(indices, 0);
        raiz.GetComponent<MeshFilter>().sharedMesh = malla;
        var renderer = raiz.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        brillo.Propietario = lado;
        brillo.Total = lado.casillasLado.Count;
        brillo.Raiz = raiz;
        brillo.Malla = malla;
    }

    private static void AlinearConLado(Transform raiz, Transform lado)
    {
        // Los hijos de cada lado se recorren en combate como casillas.
        if (raiz.parent != lado.parent)
            raiz.SetParent(lado.parent, false);
        raiz.SetLocalPositionAndRotation(lado.localPosition, lado.localRotation);
        raiz.localScale = lado.localScale;
    }

    private static void AgregarBorde(Transform lado, Transform plano, Bounds caja, Color32 color,
        List<Vector3> vertices, List<Color32> colores, List<int> indices)
    {
        int inicio = vertices.Count;
        Vector3 luzSobreElBorde = plano.up * .012f;
        for (int anillo = 0; anillo < Radios.Length; anillo++)
        {
            float radio = Radios[anillo];
            color.a = Opacidades[anillo];
            for (int esquina = 0; esquina < 4; esquina++)
            {
                float x = esquina == 0 || esquina == 3 ? -1f : 1f;
                float z = esquina < 2 ? -1f : 1f;
                var punto = caja.center + new Vector3(x * caja.size.x * radio, 0f, z * caja.size.z * radio);
                vertices.Add(lado.InverseTransformPoint(plano.TransformPoint(punto) + luzSobreElBorde));
                colores.Add(color);
            }
        }
        for (int anillo = 0; anillo < Radios.Length - 1; anillo++)
        {
            int exterior = inicio + anillo * 4;
            int interior = exterior + 4;
            for (int ladoAnillo = 0; ladoAnillo < 4; ladoAnillo++)
            {
                int siguiente = (ladoAnillo + 1) % 4;
                indices.Add(exterior + ladoAnillo);
                indices.Add(interior + ladoAnillo);
                indices.Add(exterior + siguiente);
                indices.Add(exterior + siguiente);
                indices.Add(interior + ladoAnillo);
                indices.Add(interior + siguiente);
            }
        }
    }

    private sealed class Lado
    {
        internal LadoManager Propietario;
        internal int Total;
        internal GameObject Raiz;
        internal Mesh Malla;

        internal void Ocultar()
        {
            if (Raiz != null) Raiz.SetActive(false);
        }

        internal void Liberar()
        {
            Ocultar();
            if (Raiz != null) Object.Destroy(Raiz);
            if (Malla != null) Object.Destroy(Malla);
            Raiz = null;
            Malla = null;
        }
    }
}
