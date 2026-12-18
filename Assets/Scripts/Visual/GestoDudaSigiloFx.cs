
using UnityEngine;
using UnityEngine.UI;

// Capa visual sobre la malla que el enemigo ya está usando. No cambia sprite,
// velocidad, Animator ni pose lógica, y no ejecuta efectos de salvación.
[DisallowMultipleComponent]
internal sealed class GestoDudaSigiloFx : BaseMeshEffect
{
    readonly GestoSalvacion gesto = new GestoSalvacion(false);
    float segundos;
    float peso;

    internal void Mostrar(float transcurrido, float duracion)
    {
        segundos = Mathf.Max(0f, transcurrido);
        // Fundir el último gesto al reposo aunque los 3 s corten a mitad de fase.
        peso = 1f - Mathf.SmoothStep(0f, 1f, (segundos - (duracion - .16f)) / .16f);
        Actualizar();
    }

    internal void Terminar()
    {
        if (peso == 0f) return;
        peso = 0f;
        Actualizar();
    }

    void Actualizar()
    {
        if (graphic != null) graphic.SetVerticesDirty();
    }

    protected override void OnDisable()
    {
        peso = 0f;
        base.OnDisable();
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (IsActive() && peso > 0f) gesto.AplicarMentalDuda(vh, segundos, peso);
    }
}

