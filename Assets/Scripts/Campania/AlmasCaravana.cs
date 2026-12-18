using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Una cinta por alma. Guardamos el recorrido en el mundo para que la estela
// quede atrás aunque se mueva o gire el objeto que lleva la malla.
internal sealed class GeometriaAlmas
{
    const int Tramos = 20;
    const int Paso = 8 + 2 * (Tramos + 1);
    const float Intervalo = .9f / Tramos;
    readonly Mesh malla;
    readonly Vector3[] puntos, tangentes;
    readonly Vector3[,] historial;
    readonly float[] tiempos;
    readonly Vector3[] anteriores;

    public GeometriaAlmas(Mesh destino, float[] fases)
    {
        malla = destino;
        int n = fases.Length;
        puntos = new Vector3[n * Paso];
        tangentes = new Vector3[puntos.Length];
        historial = new Vector3[n, Tramos + 1];
        tiempos = new float[n];
        anteriores = new Vector3[n];
        var uv = new List<Vector4>(puntos.Length);
        var indices = new List<int>();
        for (int i = 0; i < n; i++)
        {
            tiempos[i] = -1;
            for (int parte = 0; parte < 2; parte++)
            {
                int k = uv.Count;
                for (int q = 0; q < 4; q++)
                    uv.Add(new Vector4(q == 0 || q == 3 ? -1 : 1, q < 2 ? -1 : 1, fases[i], parte));
                indices.AddRange(new[] { k, k+2, k+1, k, k+3, k+2 });
            }
            for (int j = 0; j <= Tramos; j++)
            {
                int k = uv.Count;
                float edad = (float)j / Tramos;
                uv.Add(new Vector4(-1, edad, fases[i], 2));
                uv.Add(new Vector4(1, edad, fases[i], 2));
                if (j < Tramos) indices.AddRange(new[] { k, k+1, k+2, k+1, k+3, k+2 });
            }
        }
        malla.Clear();
        malla.vertices = puntos;
        malla.SetUVs(0, uv);
        malla.SetTriangles(indices, 0);
    }

    public void Dibujar(int i, Matrix4x4 local, Vector3 pie, Vector3 cabeza, float dt)
    {
        if (tiempos[i] < 0 || dt >= .9f || (anteriores[i] - cabeza).sqrMagnitude > 1f)
        {
            for (int j = 0; j <= Tramos; j++) historial[i,j] = cabeza;
            tiempos[i] = 0;
        }
        else
        {
            tiempos[i] += dt;
            while (tiempos[i] >= Intervalo)
            {
                tiempos[i] -= Intervalo;
                for (int j = Tramos; j > 0; j--) historial[i,j] = historial[i,j-1];
                historial[i,0] = Vector3.Lerp(cabeza, anteriores[i], tiempos[i] / dt);
            }
        }
        anteriores[i] = cabeza;
        int k = i * Paso;
        Vector3 baseLocal = local.MultiplyPoint3x4(pie);
        Vector3 cima = local.MultiplyPoint3x4(cabeza);
        for (int j = 0; j < 4; j++)
        {
            puntos[k+j] = baseLocal;
            puntos[k+4+j] = cima;
        }
        k += 8;
        puntos[k] = puntos[k+1] = cima;
        for (int j = 1; j <= Tramos; j++)
        {
            Vector3 p = Vector3.Lerp(historial[i,j], historial[i,j-1], tiempos[i] / Intervalo);
            puntos[k+2*j] = puntos[k+2*j+1] = local.MultiplyPoint3x4(p);
        }
        for (int j = k; j <= k+2*Tramos; j += 2)
            tangentes[j] = tangentes[j+1] = puntos[Mathf.Min(k+2*Tramos,j+2)] - puntos[Mathf.Max(k,j-2)];
    }

    public void Actualizar()
    {
        malla.vertices = puntos;
        malla.normals = tangentes;
        malla.RecalculateBounds();
        var limites = malla.bounds;
        limites.Expand(5f);
        malla.bounds = limites;
    }
}

[DisallowMultipleComponent]
public sealed class AlmasCaravana : MonoBehaviour
{
    Mesh malla;
    Material luz;
    GeometriaAlmas almas;
    float reloj;
    ParticleSystemRenderer original;
    MeshRenderer coro;

    void OnEnable()
    {
        if (coro == null)
        {
            var shader = Resources.Load<Shader>("BosqueArdienteAlmas");
            if (shader == null || !shader.isSupported || !TryGetComponent(out original)) return;
            var go = new GameObject("Almas de la caravana") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            malla = new Mesh { name = "Almas viajeras", hideFlags = HideFlags.DontSave };
            malla.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            coro = go.AddComponent<MeshRenderer>();
            coro.shadowCastingMode = ShadowCastingMode.Off;
            coro.receiveShadows = false;
            coro.sharedMaterial = luz = new Material(shader) { hideFlags = HideFlags.DontSave };
            luz.SetVector("_ClimaBosque", new Vector4(0,0,0,1));
        }
        original.forceRenderingOff = true;
        coro.enabled = true;
        almas = new GeometriaAlmas(malla, new[] { .35f, 3.76f });
    }

    void LateUpdate()
    {
        if (almas == null) return;
        float dt = Time.deltaTime;
        reloj += dt;
        luz.SetFloat("_Reloj", reloj);
        var local = transform.worldToLocalMatrix;
        for (int i = 0; i < 2; i++)
        {
            float fase = reloj * 1.15f + i * Mathf.PI;
            Vector3 centro = transform.position;
            Vector3 cabeza = centro + new Vector3(.32f * Mathf.Cos(fase),
                .13f * Mathf.Sin(fase * 1.6f), .27f * Mathf.Sin(fase));
            Vector3 pie = cabeza;
            pie.y = transform.parent.position.y + .12f;
            almas.Dibujar(i, local, pie, cabeza, dt);
        }
        almas.Actualizar();
    }

    void OnDisable()
    {
        if (original != null) original.forceRenderingOff = false;
        if (coro != null) coro.enabled = false;
    }

    void OnDestroy()
    {
        if (coro != null) Destroy(coro.gameObject);
        if (malla != null) Destroy(malla);
        if (luz != null) Destroy(luz);
    }
}
