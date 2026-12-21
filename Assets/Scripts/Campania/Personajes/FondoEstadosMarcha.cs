using UnityEngine;
using UnityEngine.UI;

// Sustituye a la grilla sólo en marcha. El centro queda libre para la cara
// y la esquina inferior derecha para la actividad (tarjeta de 111 x 133).
public sealed class FondoEstadosMarcha : MaskableGraphic, ILayoutGroup
{
    int cantidad;
    int Izquierda => cantidad <= 6 ? 4 : 5;
    int Derecha => cantidad <= 6 ? 2 : 3;
    float Lado => cantidad <= 6 ? 25 : cantidad <= 10 ? 20 : 18;
    float Paso => cantidad <= 6 ? 26 : 20;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    void OnTransformChildrenChanged() => SetLayoutDirty();

    public void SetLayoutHorizontal()
    {
        cantidad = 0;
        foreach (Transform hijo in transform)
            if (hijo.gameObject.activeSelf) cantidad++;

        int i = 0;
        foreach (RectTransform hijo in transform)
        {
            if (!hijo.gameObject.activeSelf) continue;
            float x = 0, y = i * Paso;
            if (i >= Izquierda + Derecha)
            {
                int extra = i - Izquierda - Derecha;
                x = (1 + extra % 3) * Lado;
                y = (4 - extra / 3) * Paso;
            }
            else if (i >= Izquierda)
            {
                x = 108 - Lado;
                y = (i - Izquierda) * Paso;
            }
            hijo.anchorMin = hijo.anchorMax = hijo.pivot = Vector2.up;
            hijo.sizeDelta = Vector2.one * Lado;
            hijo.anchoredPosition = new Vector2(x, -y);
            i++;
        }
        SetVerticesDirty();
    }

    public void SetLayoutVertical() { }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();
        if (cantidad == 0) return;
        Columna(vertices, 0, Lado, Mathf.Min(Izquierda, cantidad), false);
        if (cantidad > Izquierda)
            Columna(vertices, 108, 108 - Lado, Mathf.Min(Derecha, cantidad - Izquierda), true);
        int extras = cantidad - Izquierda - Derecha;
        if (extras > 0)
        {
            float fin = Lado * (1 + Mathf.Min(3, extras));
            Franja(vertices, Lado, fin, 68, 83, 94, 102, 205, 205);
            Franja(vertices, fin, fin + 9, 68, 83, 94, 102, 205, 0);
        }
    }

    void Columna(VertexHelper v, float borde, float fin, int n, bool derecha)
    {
        float sentido = derecha ? -1 : 1;
        float alto = (n - 1) * Paso + Lado;
        float cola = Mathf.Min(102, alto + 16);
        float cuerpo = Mathf.Min(alto - 5, cola - 14);
        float interior = borde + 8 * sentido;
        Franja(v, borde, interior, -3, 4, cuerpo, cola, 0, 215);
        Franja(v, interior, fin, -3, 4, cuerpo, cola, 215, 215);
        Franja(v, fin, fin + 15 * sentido, -3, 4, cuerpo, cola, 215, 0);
    }

    static void Franja(VertexHelper v, float x0, float x1, float inicio, float cima,
                       float cuerpo, float cola, byte a, byte b)
    {
        if (x0 > x1)
        {
            (x0, x1) = (x1, x0);
            (a, b) = (b, a);
        }
        int indice = v.currentVertCount;
        void Fila(float y, byte izq, byte der)
        {
            v.AddVert(new Vector3(x0, -y), new Color32(0, 0, 0, izq), Vector2.zero);
            v.AddVert(new Vector3(x1, -y), new Color32(0, 0, 0, der), Vector2.zero);
        }
        Fila(inicio, 0, 0);
        Fila(cima, a, b);
        Fila(cuerpo, a, b);
        Fila(cola, 0, 0);
        for (int j = indice; j < indice + 6; j += 2)
        {
            v.AddTriangle(j, j + 1, j + 2);
            v.AddTriangle(j + 2, j + 1, j + 3);
        }
    }
}
