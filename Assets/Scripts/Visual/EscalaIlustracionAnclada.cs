using UnityEngine;
using UnityEngine.UI;

// Escala solo la geometría del sprite; el RectTransform y sus hijos no cambian.
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public sealed class EscalaIlustracionAnclada : BaseMeshEffect
{
    [SerializeField, Min(.01f)] float factor = 1f;

    public override void ModifyMesh(VertexHelper malla)
    {
        if (!IsActive() || Mathf.Approximately(factor, 1f) || malla.currentVertCount == 0) return;

        UIVertex vertice = default;
        float yApoyo = float.PositiveInfinity;
        float xCentro = graphic.rectTransform.rect.center.x;
        for (int i = 0; i < malla.currentVertCount; i++)
        {
            malla.PopulateUIVertex(ref vertice, i);
            yApoyo = Mathf.Min(yApoyo, vertice.position.y);
        }

        for (int i = 0; i < malla.currentVertCount; i++)
        {
            malla.PopulateUIVertex(ref vertice, i);
            var posicion = vertice.position;
            posicion.x = xCentro + (posicion.x - xCentro) * factor;
            posicion.y = yApoyo + (posicion.y - yApoyo) * factor;
            vertice.position = posicion;
            malla.SetUIVertex(vertice, i);
        }
    }
}
