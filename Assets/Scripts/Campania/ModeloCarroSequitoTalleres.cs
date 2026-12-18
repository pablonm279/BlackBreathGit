using UnityEngine;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;

// Versiones de mapa de las maquetas aprobadas. Solo la carroceria:
// ModeloCarroSequito aporta el mismo bastidor y los dos ejes ya compartidos.
internal static class ModeloCarroSequitoTalleres
{
    const int Roble = 0x886645, Nogal = 0x644632, Oscuro = 0x50463a, Cuero = 0x4f4438;
    const int Hierro = 0x45494a, Forja = 0x323839, Canto = 0xa69572;

    internal static void Agregar(Piezas p, int id)
    {
        switch (id)
        {
            case 1: Herreros(p); break;
            case 4: Artistas(p); break;
            case 5: Herboristas(p); break;
            case 6: Desertores(p); break;
            case 7: Cronistas(p); break;
        }
    }

    static V[,] Toldo(Piezas p, (float x, float y)[] perfil, (float z, float alto, float ancho)[] tramos,
        int tela, int ribete, float caida)
    {
        var puntos = new V[tramos.Length, perfil.Length];
        for (int i = 0; i < tramos.Length; i++)
            for (int j = 0; j < perfil.Length; j++)
            {
                var (x, y) = perfil[j];
                var (z, alto, ancho) = tramos[i];
                float panza = 1 - Mathf.Min(1, Mathf.Abs(x) * .5f);
                puntos[i, j] = new(x * ancho, y + alto - (i > 0 && i < tramos.Length - 1 ? caida * panza * panza : 0), z);
            }
        for (int i = 0; i < tramos.Length - 1; i++)
        {
            for (int j = 0; j < perfil.Length - 1; j++)
                p.Quad(puntos[i, j], puntos[i + 1, j], puntos[i + 1, j + 1], puntos[i, j + 1], tela);
            p.Tubo(puntos[i, 0], puntos[i + 1, 0], .030f, .030f, ribete, 4);
            int last = perfil.Length - 1;
            p.Tubo(puntos[i, last], puntos[i + 1, last], .030f, .030f, ribete, 4);
        }
        for (int j = 0; j < perfil.Length - 1; j++)
        {
            p.Tubo(puntos[0, j], puntos[0, j + 1], .034f, .033f, ribete, 4);
            int last = tramos.Length - 1;
            p.Tubo(puntos[last, j], puntos[last, j + 1], .034f, .033f, ribete, 4);
        }
        return puntos;
    }

    static void Artistas(Piezas p)
    {
        p.Caja(new(0, 2.52f, .24f), new(3.67f, .177f, 4.92f), 0xa88156);
        foreach (int lado in new[] { -1, 1 })
        {
            foreach (float z in new[] { -2.19f, -.045f })
            {
                p.Palo(new(lado * 1.75f, 2.60f, z), new(lado * 1.72f, 5.30f, z), .085f, Nogal);
                p.Palo(new(lado * 1.75f, 4.50f, z), new(lado * 1.27f, 5.223f, z), .067f, Nogal);
            }
            V Pliegue(float u, float ancho, float v) => new((1.79f - ancho * v) * lado,
                5.37f - 2.66f * u - .075f * v, .236f + .13f * Mathf.Cos(v * Mathf.PI * 4) * (.78f - .24f * u) + .05f * u);
            var bandas = new (float u, float w)[] { (0, 1.10f), (.22f, .87f), (.60f, .54f), (1, .89f) };
            for (int i = 0; i < bandas.Length - 1; i++)
                for (int j = 0; j < 6; j++)
                {
                    float a = j / 6f, b = (j + 1) / 6f;
                    var (u, w) = bandas[i];
                    var (v, t) = bandas[i + 1];
                    p.Quad(Pliegue(u, w, a), Pliegue(v, t, a), Pliegue(v, t, b), Pliegue(u, w, b), 0x6a3b38);
                }
        }
        Toldo(p, new (float, float)[] { (-1.96f, 4.93f), (-1.69f, 5.36f), (-1.07f, 5.64f), (-.46f, 5.75f),
            (0, 5.84f), (.46f, 5.75f), (1.07f, 5.64f), (1.69f, 5.36f), (1.96f, 4.93f) },
            new (float, float, float)[] { (-2.45f, -.016f, .95f), (-1.75f, .018f, 1), (-.82f, -.005f, 1), (.205f, .027f, 1) },
            0x854835, Cuero, .072f);
        p.Caja(new(0, 2.88f, -1.81f), new(1.63f, .58f, .7f), Cuero);
    }

    static void Fardo(Piezas p, V centro, V tam, float giro, int tela)
    {
        const int lados = 8;
        float[] largo = { -.5f, -.39f, -.15f, .18f, .39f, .5f };
        float[] volumen = { .63f, .94f, 1, .99f, .87f, .56f };
        V Punto(int fila, int i)
        {
            float f = (i + fila * .18f) * 2 * Mathf.PI / lados;
            float x = tam.x * .5f * volumen[fila] * Mathf.Cos(f);
            float y = tam.y * .5f * volumen[fila] * Mathf.Sin(f);
            float z = tam.z * largo[fila];
            return centro + new V(x * Mathf.Cos(giro) + z * Mathf.Sin(giro), y, z * Mathf.Cos(giro) - x * Mathf.Sin(giro));
        }
        for (int i = 0; i < lados; i++)
        {
            for (int j = 0; j < largo.Length - 1; j++)
                p.Quad(Punto(j, i), Punto(j, i + 1), Punto(j + 1, i + 1), Punto(j + 1, i), tela);
            if (i > 0 && i < lados - 1)
            {
                p.Tri(Punto(0, 0), Punto(0, i + 1), Punto(0, i), tela);
                p.Tri(Punto(largo.Length - 1, 0), Punto(largo.Length - 1, i), Punto(largo.Length - 1, i + 1), tela);
            }
        }
    }

    static void Herboristas(Piezas p)
    {
        const int TierraVerde = 0x69764e;
        foreach (int lado in new[] { -1, 1 })
        {
            foreach (float z in new[] { -2.37f, 1.22f })
                p.Palo(new(lado * 1.70f, 2.21f, z), new(lado * 1.67f, lado < 0 ? 4.70f : z < 0 ? 5.51f : 5.36f, z), .091f, Nogal);
            p.Caja(new(lado * 1.68f, 3.41f, -.55f), new(.14f, .23f, 3.80f), Roble);
        }
        p.Caja(new(0, 3.20f, -.78f), new(3.22f, .17f, 3.26f), 0xa88156);
        var techo = Toldo(p, new (float, float)[] { (-1.85f, 4.58f), (-1.71f, 4.86f), (-.64f, 5.27f),
                (.55f, 5.58f), (1.68f, 5.58f), (1.91f, 5.28f) },
            new (float, float, float)[] { (-2.57f, -.11f, 1), (-1.20f, -.035f, 1), (.46f, .049f, 1), (1.45f, -.187f, 1) },
            0x889057, Canto, .05f);
        V Cenefa(int fila, float x)
        {
            V a = techo[fila, 1], b = techo[fila, 2];
            return V.Lerp(a, b, (x - a.x) / (b.x - a.x)) + V.up * .021f;
        }
        for (int i = 0; i < 3; i++)
            p.Quad(Cenefa(i, -1.55f), Cenefa(i + 1, -1.55f), Cenefa(i + 1, -1.31f), Cenefa(i, -1.31f), TierraVerde);
        foreach (var (x, z, h, tono) in new (float, float, float, int)[]
            { (-1.02f,-1.72f,1.58f,TierraVerde), (-.99f,-.65f,1.44f,0x8a794c),
              (-1.03f,.46f,1.46f,0x9a9e67), (.47f,-1.40f,1.47f,0x9a9e67), (.38f,-.27f,1.55f,TierraVerde) })
            Fardo(p, new(x, 3.91f, z), new(.79f, h, .67f), .06f, tono);

        p.Caja(new(.65f, 2.90f, 1.56f), new(1.65f, .79f, 1.52f), Roble);
        V maceta = new(-1.08f, 2.53f, 1.86f);
        p.Tubo(maceta - V.up * .553f, maceta, .219f, .339f, 0x875c48, 10);
        p.Tubo(maceta - V.up * .063f, maceta + V.up * .009f, .359f, .355f, 0x875c48, 10);
        p.Tubo(maceta - V.up * .003f, maceta + V.up * .014f, .283f, .283f, 0x39362b, 8);
        var hojas = new (float a, float h, float r, float w, int c)[]
        {
            (.17f,.91f,.52f,.145f,TierraVerde), (1.19f,.72f,.51f,.17f,0x9a9e67), (2.53f,1.04f,.47f,.132f,0x889057),
            (3.73f,.80f,.59f,.174f,TierraVerde), (4.84f,.97f,.52f,.148f,0x9a9e67), (5.57f,1.13f,.29f,.121f,TierraVerde)
        };
        foreach (var (a, h, r, w, color) in hojas)
        {
            V radial = new(Mathf.Cos(a), 0, Mathf.Sin(a));
            V ala = new(Mathf.Sin(a), 0, -Mathf.Cos(a));
            V nudo = maceta + radial * (r * .41f) + V.up * (h * .52f);
            V inicio = V.Lerp(maceta, nudo, .54f), fin = maceta + radial * r + V.up * h;
            p.Tubo(maceta, inicio, .023f, .016f, TierraVerde, 4);
            V nervio = nudo + radial * .043f + V.up * .052f;
            p.Tri(inicio, nudo + ala * w, nervio, color);
            p.Tri(inicio, nervio, nudo - ala * w, color);
            p.Tri(nudo + ala * w, fin, nervio, color);
            p.Tri(nervio, fin, nudo - ala * w, color);
        }
    }

    static void Desertores(Piezas p)
    {
        const int Lona = 0x5f6663, Cierre = 0x646965;
        p.Caja(new(0, 2.153f, -.09f), new(3.27f, .35f, 4.56f), Oscuro);
        var perfil = new (float, float)[] { (-1.72f,2.39f),(-1.63f,2.60f),(-1.15f,3.62f),(-.55f,4.47f),
            (0,5.04f),(.48f,4.48f),(1.16f,3.60f),(1.64f,2.62f),(1.72f,2.40f) };
        var tramos = new (float, float, float)[] { (-2.425f,-.09f,.958f),(-1.53f,.015f,1),(-.43f,.02f,1),
            (.63f,-.025f,.99f),(1.43f,.015f,1),(2.20f,-.11f,.965f) };
        var tienda = Toldo(p, perfil, tramos, Lona, Cuero, .133f);
        foreach (int k in new[] { 0, tramos.Length - 1 })
        {
            V baseLona = new(0, 2.4f, tienda[k, 0].z);
            for (int i = 0; i < perfil.Length - 1; i++)
                p.Tri(tienda[k, i], tienda[k, i + 1], baseLona, Cierre);
        }
        p.Quad(new(-.66f,2.44f,2.212f),new(.58f,2.44f,2.212f),new(.095f,4.25f,2.213f),new(-.04f,4.34f,2.213f),0x454b48);

        var escudo = new (float z, float y)[] { (-.79f,3.98f),(-.01f,4.27f),(.75f,3.96f),
            (.65f,3.25f),(-.01f,2.72f),(-.66f,3.22f) };
        V SobreLaLona(float z, float y, float afuera) => new(-1.789f + (y - 2.63f) * .58f - afuera, y, z);
        void Placa(float fraccion, float fuera, float dorso, int color)
        {
            var frente = new V[escudo.Length];
            var detras = new V[escudo.Length];
            for (int i = 0; i < escudo.Length; i++)
            {
                var (z, y) = escudo[i];
                z = z * fraccion + .18f;
                y = 3.52f + (y - 3.52f) * fraccion;
                detras[i] = SobreLaLona(z, y, dorso);
                frente[i] = SobreLaLona(z, y, fuera);
            }
            for (int i = 0; i < escudo.Length; i++)
            {
                int j = (i + 1) % escudo.Length;
                p.Quad(detras[i], detras[j], frente[j], frente[i], color);
                if (i > 0 && i < escudo.Length - 1)
                    p.Tri(frente[0], frente[i], frente[j], color);
            }
        }
        Placa(1, .107f, .012f, Hierro);
        Placa(.83f, .144f, .107f, 0x776f61);
        V[] marca = { SobreLaLona(.35f,4.12f,.153f), SobreLaLona(-.01f,3.66f,.153f),
            SobreLaLona(.37f,3.72f,.153f), SobreLaLona(.10f,2.89f,.153f) };
        for (int i = 0; i < marca.Length - 1; i++)
            p.Tubo(marca[i], marca[i + 1], .047f, .043f, Forja, 5);
    }

    static void Archivar(Piezas p, (float z, float ancho, float techo)[] secciones)
    {
        var m = new V[secciones.Length][];
        for (int i = 0; i < secciones.Length; i++)
        {
            var (z, w, techo) = secciones[i];
            m[i] = new V[] { new(-w*.88f,2.48f,z),new(-w,2.94f,z),new(-w,techo-.23f,z),new(-w*.90f,techo,z),
                new(w*.91f,techo,z),new(w,techo-.23f,z),new(w,2.86f,z),new(w*.88f,2.48f,z) };
        }
        for (int i = 0; i < m.Length - 1; i++)
            for (int j = 0; j < 8; j++)
            {
                int k = (j + 1) % 8;
                p.Quad(m[i][j],m[i + 1][j],m[i + 1][k],m[i][k],0x605b49);
            }
        for (int j = 1; j < 7; j++)
        {
            p.Tri(m[0][0],m[0][j],m[0][j + 1],0x605b49);
            p.Tri(m[^1][0],m[^1][j + 1],m[^1][j],0x605b49);
        }
    }

    static void Cronistas(Piezas p)
    {
        p.Caja(new(0, 2.235f, -.59f), new(3.03f, .495f, 3.60f), Nogal);
        Archivar(p, new (float, float, float)[] { (-2.54f,1.56f,5.22f),(-2.07f,1.66f,5.50f),
            (-.09f,1.71f,5.24f),(1.20f,1.59f,4.56f) });
        V Tabla(float x, float z, float alza = 0) => new(x, 5.303f - (z + .175f) * .52f + alza, z);
        V a = Tabla(-1.50f,-.155f), b = Tabla(1.50f,-.155f), c = Tabla(1.42f,1.84f), d = Tabla(-1.42f,1.84f);
        p.Quad(a,b,c,d,0x6c4d39);
        V baseTabla = V.down * .11f;
        p.Quad(a,a+baseTabla,b+baseTabla,b,Nogal);
        p.Quad(b,b+baseTabla,c+baseTabla,c,Nogal);
        p.Quad(c,c+baseTabla,d+baseTabla,d,Nogal);
        p.Quad(d,d+baseTabla,a+baseTabla,a,Nogal);
        p.Quad(Tabla(-1.17f,.16f,.078f),Tabla(1.17f,.16f,.078f),Tabla(1.055f,1.52f,.078f),Tabla(-1.055f,1.52f,.078f),0xe1d1aa);
        foreach (float z in new[] { .29f, 1.28f })
            p.Tubo(Tabla(-1.16f,z,.104f), Tabla(1.16f,z,.104f), .037f, .037f, 0x66654d, 5);
        foreach (var (z, hasta) in new (float, float)[] { (.615f,.75f),(.770f,.51f),(.925f,.63f),(1.08f,.22f) })
            p.Quad(Tabla(-.8f,z,.080f),Tabla(hasta,z+.015f,.080f),Tabla(hasta,z+.036f,.080f),Tabla(-.8f,z+.025f,.080f),0x907b5e);
        foreach (int s in new[] { -1, 1 })
            foreach (float z in new[] { -1.80f, -.32f })
            {
                p.Caja(new(s*1.695f,3.52f,z),new(.10f,1.02f,1.17f),0x8f775d);
                p.Caja(new(s*1.755f,3.57f,z),new(.043f,.23f,.38f),Cuero);
            }
        p.Tubo(new(-1.35f,2.26f,2.17f),new(1.35f,2.26f,2.17f),.255f,.24f,0x66654d,9);
    }

    static void Herreros(Piezas p)
    {
        // Lámina aprobada: media lona gris, yunque despejado adelante,
        // fragua baja con tres brasas mates y herramientas sujetas a la caja.
        const int Lona = 0x758279, LonaSombra = 0x515e57, Yunque = 0x657070;
        foreach (int s in new[] { -1, 1 })
            foreach (float z in new[] { -2.52f, -.57f })
                p.Palo(new(s * 1.66f, 1.99f, z), new(s * 1.66f, 4.86f, z), .093f, Nogal);
        var perfil = new (float, float)[] { (-1.85f,4.66f),(-1.66f,4.86f),(0,5.90f),(1.66f,4.86f),(1.85f,4.66f) };
        var techo = Toldo(p, perfil, new (float, float, float)[] { (-2.62f,0,1), (-.53f,.015f,1) }, Lona, 0x997b53, 0);
        p.Quad(techo[0,2] - V.up*.04f, techo[0,3] - V.up*.045f, techo[1,3] - V.up*.045f, techo[1,2] - V.up*.04f, LonaSombra);

        V fragua = new(0, 2.52f, -1.65f);
        p.Caja(fragua, new(1.46f, 1.02f, 1.38f), Forja);
        p.Caja(new(0, 3.02f, -1.65f), new(1.55f, .12f, 1.44f), Hierro);
        foreach (int lado in new[] { -1, 1 })
        {
            p.Caja(new(lado*.68f,3.16f,-1.65f),new(.15f,.17f,1.42f),Hierro);
            p.Caja(new(0,3.16f,-1.65f+lado*.637f),new(1.23f,.17f,.15f),Hierro);
        }
        foreach (var (x,z,t) in new (float,float,int)[] { (-.28f,-1.74f,0x864f34),(.12f,-1.48f,0x77513d),(.28f,-1.88f,0x6e4b3c) })
            p.Tubo(new(x,3.086f,z),new(x+.04f,3.205f,z),.16f,.101f,t,5);

        p.Caja(new(0,2.097f,.73f),new(1.52f,.23f,1.34f),Nogal);
        p.Tubo(new(0,2.205f,.73f),new(0,3.21f,.73f),.61f,.47f,Oscuro,8);
        p.Caja(new(0,3.23f,.72f),new(1.15f,.16f,.96f),Hierro);
        p.Caja(new(0,3.51f,.71f),new(.58f,.50f,.67f),Forja);
        p.Caja(new(0,3.85f,.655f),new(1.18f,.23f,1.07f),Yunque);
        V punta = new(0,3.936f,1.63f);
        V r1 = new(-.46f,3.965f,1.17f), r2 = new(.46f,3.965f,1.17f);
        V v1 = new(-.35f,3.752f,1.17f), v2 = new(.35f,3.752f,1.17f);
        V cara = new(0,3.845f,1.63f);
        p.Tri(r1,r2,punta,Yunque);
        p.Quad(r1,punta,cara,v1,Hierro);
        p.Quad(punta,r2,v2,cara,Hierro);
        p.Quad(v1,cara,v2,new(0,3.752f,1.15f),Forja);
        p.Caja(new(.12f,3.969f,.50f),new(.18f,.012f,.17f),Forja);
        foreach (int lado in new[] { -1, 1 })
        {
            p.Palo(new(lado*1.98f,1.96f,-1.08f),new(lado*1.98f,2.60f,-.91f),.060f,Roble);
            p.Caja(new(lado*1.98f,2.67f,-.91f),new(.22f,.145f,.26f),Yunque);
            p.Tubo(new(lado*2.03f,2.45f,.34f),new(lado*2.03f,1.92f,.69f),.039f,.036f,Forja,5);
            p.Tubo(new(lado*2.03f,2.45f,.69f),new(lado*2.03f,1.92f,.34f),.039f,.036f,Forja,5);
        }
    }
}
