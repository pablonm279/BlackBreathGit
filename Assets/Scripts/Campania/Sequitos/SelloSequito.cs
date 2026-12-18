using UnityEngine;
using UnityEngine.UI;

// Insignias de trazo angular. El mismo dibujo sirve para la lista y para el encabezado.
[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SelloSequito : MaskableGraphic
{
    // Signos del asentamiento, fuera de la numeración de los séquitos.
    internal const int Jarra = -1;
    internal const int Fuente = -2;
    internal const int Luna = -3;
    int id;
    bool sinEscudo;

    internal static Color Tinta(int id) => id switch
    {
        Jarra => new Color32(232, 157, 111, 255),
        Fuente => new Color32(157, 205, 172, 255),
        Luna => new Color32(168, 193, 227, 255),
        1 => new Color32(237, 157, 98, 255),
        2 => new Color32(151, 207, 180, 255),
        3 => new Color32(233, 198, 116, 255),
        4 => new Color32(224, 150, 151, 255),
        5 => new Color32(179, 204, 131, 255),
        6 => new Color32(163, 190, 207, 255),
        7 => new Color32(222, 191, 145, 255),
        8 => new Color32(194, 192, 174, 255),
        9 => new Color32(204, 164, 211, 255),
        10 => new Color32(246, 212, 139, 255),
        _ => new Color32(200, 164, 139, 255)
    };

    internal static void Instalar(RectTransform padre, int id, float x, float lado, bool activo)
    {
        var rect = padre.Find("SeqSello") as RectTransform ?? VistaCampaniaUI.Rect(padre, "SeqSello");
        rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(lado, lado);
        rect.anchoredPosition = new Vector2(x, 0);
        if (!rect.TryGetComponent<SelloSequito>(out var sello))
            sello = rect.gameObject.AddComponent<SelloSequito>();
        sello.raycastTarget = false;
        sello.id = id;
        sello.color = activo ? Tinta(id) : Color.Lerp(Tinta(id), new Color32(134, 122, 99, 255), .54f);
        sello.SetVerticesDirty();
    }

    internal void MostrarSimbolo(int simbolo, Color tinta)
    {
        id = simbolo;
        sinEscudo = true;
        color = tinta;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float escala = rect.width / 48f;
        Vector2 P(float x, float y) => rect.center + new Vector2(x - 24, 24 - y) * escala;

        void Trazo(float grosor, params float[] puntos)
        {
            for (int i = 2; i < puntos.Length; i += 2)
            {
                Vector2 a = P(puntos[i - 2], puntos[i - 1]), b = P(puntos[i], puntos[i + 1]);
                Vector2 d = (b - a).normalized * (grosor * escala / 2.5f);
                Vector2 n = new Vector2(-d.y, d.x);
                int v = mesh.currentVertCount;
                mesh.AddVert(a - d + n, color, Vector2.zero);
                mesh.AddVert(b + d + n, color, Vector2.zero);
                mesh.AddVert(b + d - n, color, Vector2.zero);
                mesh.AddVert(a - d - n, color, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2);
                mesh.AddTriangle(v, v + 2, v + 3);
                // Desvanecer los cantos sin depender del antialiasing del Canvas.
                Color32 borde = color;
                borde.a = 0;
                n += n.normalized * .7f;
                mesh.AddVert(a - d + n, borde, Vector2.zero);
                mesh.AddVert(b + d + n, borde, Vector2.zero);
                mesh.AddVert(b + d - n, borde, Vector2.zero);
                mesh.AddVert(a - d - n, borde, Vector2.zero);
                mesh.AddTriangle(v + 4, v + 5, v + 1);
                mesh.AddTriangle(v + 4, v + 1, v);
                mesh.AddTriangle(v + 3, v + 2, v + 6);
                mesh.AddTriangle(v + 3, v + 6, v + 7);
            }
        }

        if (!sinEscudo)
        {
            Trazo(1.25f, 3,19, 3,9, 17,4);
            Trazo(1.25f, 31,4, 45,9, 45,19);
            Trazo(1.25f, 5,30, 10,37, 24,46, 38,37, 43,30);
        }
        switch (id)
        {
            case Jarra:
                Trazo(2.2f, 13,16, 14,34, 30,34, 31,16, 13,16);
                Trazo(2, 31,19, 37,19, 37,26, 31,29);
                Trazo(1.7f, 19,21, 19,30);
                Trazo(1.7f, 25,21, 25,30);
                Trazo(1.8f, 14,15, 14,12, 18,10, 21,12, 25,9, 30,11, 30,15);
                break;
            case Fuente:
                Trazo(2, 11,26, 37,26, 32,31, 16,31, 11,26);
                Trazo(2, 15,35, 33,35);
                Trazo(2, 17,16, 31,16, 27,20, 21,20, 17,16);
                Trazo(2, 24,20, 24,25);
                Trazo(1.8f, 24,15, 24,9);
                Trazo(1.6f, 18,18, 14,19, 13,22);
                Trazo(1.6f, 30,18, 34,19, 35,22);
                break;
            case Luna:
                Trazo(2.2f, 23,10, 16,14, 12,21, 14,29, 21,34, 29,34, 36,28, 29,29, 22,25, 19,18, 23,10);
                Trazo(1.7f, 31,12, 31,21);
                Trazo(1.7f, 27,17, 35,17);
                break;
            case 1: // Yunque
                Trazo(2.6f, 9,16, 39,16, 33,23, 29,23, 28,29, 34,33, 15,33, 20,29, 19,23, 15,23, 9,16);
                Trazo(2, 19,12, 35,12);
                break;
            case 2: // Cruz
                Trazo(2.5f, 20,10, 28,10, 28,19, 37,19, 37,27, 28,27, 28,36, 20,36, 20,27, 11,27, 11,19, 20,19, 20,10);
                break;
            case 3: // Balanza
                Trazo(2.5f, 24,10, 24,34);
                Trazo(2, 18,34, 30,34);
                Trazo(2, 11,16, 24,14, 37,16);
                for (int x = 14; x <= 34; x += 20)
                {
                    Trazo(1.6f, x-5,25, x,16, x+5,25, x-5,25);
                    Trazo(2, x-5,25, x,29, x+5,25);
                }
                break;
            case 4: // Lira
                Trazo(2.6f, 17,10, 12,15, 13,25, 21,32, 27,32, 35,25, 36,15, 31,10);
                Trazo(2, 13,17, 35,17);
                for (int x = 19; x <= 29; x += 5) Trazo(1.6f, x,17, x,28);
                Trazo(2, 18,36, 30,36);
                break;
            case 5: // Brote
                Trazo(2.3f, 24,37, 24,20, 29,13, 37,10, 35,18, 29,22, 24,22);
                Trazo(2.3f, 24,30, 16,27, 11,17, 20,20, 24,27);
                Trazo(2, 24,35, 34,28);
                break;
            case 6: // Escudo partido
                Trazo(2.4f, 12,14, 24,10, 36,14, 34,27, 24,37, 14,27, 12,14);
                Trazo(2, 26,10, 21,23, 27,21, 22,34);
                break;
            case 7: // Pluma
                Trazo(2, 12,36, 31,17);
                Trazo(2.3f, 17,30, 18,21, 26,13, 37,10, 34,21, 28,23, 30,25, 24,30, 17,30);
                Trazo(2, 22,35, 31,35);
                break;
            case 8: // Tienda
                Trazo(2.5f, 10,31, 27,10);
                Trazo(2.5f, 38,31, 21,10);
                Trazo(2, 11,31, 19,31, 24,23, 29,31, 37,31);
                break;
            case 9: // Corona
                Trazo(2.5f, 15,28, 11,15, 19,21, 24,11, 29,21, 37,15, 33,28, 15,28);
                Trazo(2.5f, 17,33, 31,33);
                break;
            case 10: // Sol radiante
                Trazo(2.4f, 24,15, 32,23, 24,31, 16,23, 24,15);
                for (int i = 0; i < 8; ++i)
                {
                    float x = Mathf.Cos(i * Mathf.PI / 4), y = Mathf.Sin(i * Mathf.PI / 4);
                    Trazo(2, 24+10*x,23+10*y, 24+14*x,23+14*y);
                }
                break;
            case 11: // Eslabones abiertos
                Trazo(2.5f, 19,23, 11,29, 11,33, 15,36, 19,35, 25,29);
                Trazo(2.5f, 29,23, 37,17, 37,13, 33,10, 29,11, 23,17);
                Trazo(2, 13,13, 18,18);
                Trazo(2, 30,28, 35,33);
                break;
        }
    }
}
