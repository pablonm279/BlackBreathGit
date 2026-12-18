using UnityEngine;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;

// Mismo espacio de modelo, desgaste y paleta que Guarniciones. Una malla fija y
// otra para el eje; las cajas, toldos y camillas no necesitan objetos ni colliders.
internal static class ModeloCarroSequito
{
    const int Madera = 0x795c43, Nogal = 0x503828, Cuero = 0x44372f, Bronce = 0xb18c54;
    const int Aro = 0x373736, Marfil = 0xf2e2bd, Teal = 0x216054;
    internal const float Radio = 1.16f, Enganche = 4.85f, Trasera = 2.95f, SeparacionEjes = 1.51f;

    internal static Mesh Chasis(int id, GeometriaCarrosAprobados geometria)
    {
        var p = new Piezas();
        int tabla = id switch
        {
            4 => 0x6c4d39, // Artistas.
            5 => 0x8f775d, // Herboristas.
            6 => 0x605b49, // Desertores.
            7 => 0x6c4d39, // Cronistas.
            8 => 0x8f775d, // Refugiados.
            9 => 0x594543, // Nobles.
            10 => 0x695749, // Clerigos del Sol Purificador.
            11 => 0x7b654c, // Esclavos.
            _ => Madera
        };
        int canto = id >= 4 ? tabla : Bronce;
        p.Caja(new(0, 1.64f, 0), new(3.96f, .38f, 5.66f), Nogal);
        p.Caja(new(0, 1.9f, 0), new(4.04f, .17f, 5.72f), tabla);
        p.Caja(new(0, 1.63f, -2.88f), new(.55f, .26f, .31f), Aro);
        for (int s = -1; s <= 1; s += 2)
        {
            p.Palo(new(s * 1.48f, 1.5f, 2.24f), new(0, 1.64f, Enganche), .14f, Madera);
            p.Caja(new(s * 1.92f, 2.21f, 0), new(.17f, .52f, 5.72f), tabla);
            p.Caja(new(s * 1.92f, 2.51f, 0), new(.22f, .11f, 5.77f), canto);
            p.Caja(new(0, 2.2f, s * 2.77f), new(3.8f, .47f, .16f), tabla);
            foreach (float z in new[] { -2.66f, 2.66f })
                p.Caja(new(1.99f * s, 2.1f, z), new(.21f, .99f, .22f), Aro);
        }
        if (id >= 8) return geometria.Montar(id, p);
        if (id == 3) Puesto(p);
        else if (id == 2) Enfermeria(p);
        else ModeloCarroSequitoTalleres.Agregar(p, id);
        return p.Malla();
    }

    internal static Mesh Ruedas()
    {
        var p = new Piezas();
        p.Palo(new(-2.6f, 0, 0), new(2.6f, 0, 0), .2f, Aro);
        for (int s = -1; s <= 1; s += 2)
        {
            V centro = new(s * 2.25f, 0, 0), ancho = V.right * .17f;
            p.Tubo(centro - ancho, centro + ancho * 2.2f, .36f, .26f, Bronce);
            V Radial(int i) => Quaternion.AngleAxis(i * 22.5f, V.right) * V.up;
            for (int i = 0; i < 16; i++)
            {
                V a = centro + Radial(i) * Radio, b = centro + Radial(i + 1) * Radio;
                V c = centro + Radial(i) * 1.02f, d = centro + Radial(i + 1) * 1.02f;
                p.Quad(a - ancho, a + ancho, b + ancho, b - ancho, Aro);
                p.Quad(a + ancho, c + ancho, d + ancho, b + ancho, Madera);
                p.Quad(a - ancho, b - ancho, d - ancho, c - ancho, Madera);
                p.Quad(c - ancho, d - ancho, d + ancho, c + ancho, Nogal);
                if ((i & 1) == 0) p.Palo(centro, c, .097f, Madera);
            }
        }
        return p.Malla();
    }

    static void Puesto(Piezas p)
    {
        // Toldo de cinco gajos, bordes festoneados y arcones apilados.
        p.Palo(new(0, 5.84f, -2.9f), new(0, 5.84f, 2.9f), .1f, Bronce);
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (float z in new[] { -2.63f, 2.63f })
                p.Palo(new(s * 1.74f, 2, z), new(s * 1.74f, 5.11f, z), .12f, Nogal);
            for (int i = 0; i < 5; i++)
            {
                int tela = i % 2 == 0 ? 0xaf4430 : 0xe6b961;
                float z = -2.85f + 1.14f * i;
                V largo = V.forward * 1.14f;
                V a = new(0, 5.91f, z), b = new(1.36f * s, 5.57f, z), c = new(2.48f * s, 4.63f, z);
                V d = c - V.up * .36f, pico = d + largo * .5f - V.up * .32f;
                p.Quad(a, a + largo, b + largo, b, tela);
                p.Quad(b, b + largo, c + largo, c, tela);
                p.Quad(c, c + largo, d + largo, d, tela);
                p.Tri(d, d + largo, pico, tela);
                p.Palo(d, pico, .053f, Bronce);
                p.Palo(pico, d + largo, .053f, Bronce);
            }
            for (int i = -1; i <= 1; i++)
            {
                V centro = new(s * .91f, 2.63f, i * 1.67f);
                p.Caja(centro, new(1.72f, 1.29f, 1.55f), i == 0 ? Nogal : 0xab7643);
                p.Caja(centro + V.up * .66f, new(1.75f, .15f, 1.6f), Madera);
                foreach (float z in new[] { -.5f, .5f })
                    p.Caja(centro + V.forward * z, new(1.79f, 1.51f, .14f), Cuero);
                p.Caja(centro + new V(.9f * s, .31f, 0), new(.09f, .32f, .25f), Bronce);
            }
            p.Tubo(new(s * .93f, 3.79f, -2.13f), new(s * .93f, 3.79f, .72f),
                .44f, .44f, s == 1 ? 0x738578 : 0xb47842);
        }
    }

    static void Enfermeria(Piezas p)
    {
        // Tienda de lino clara, sello verde cosido a ambas aguas y camillas
        // plegadas por fuera, con los mangos sobresaliendo de la caja.
        for (int s = -1; s <= 1; s += 2)
        {
            V a = new(0, 6.22f, -2.61f), b = new(s * 2f, 4.86f, -2.61f);
            V c = new(s * 1.9f, 2.39f, -2.61f), largo = V.forward * 5.22f;
            p.Quad(a, a + largo, b + largo, b, Marfil);
            p.Quad(b, b + largo, c + largo, c, 0xd3c6a5);
            foreach (var extremo in new[] { V.zero, largo })
            {
                V borde = new(0, 2.4f, -2.61f);
                p.Quad(a + extremo, b + extremo, c + extremo, borde + extremo, 0xd4c6a0);
                p.Palo(a + extremo, b + extremo, .097f, Teal);
                p.Palo(b + extremo, c + extremo, .093f, Cuero);
                p.Palo(a + extremo, borde + extremo, .073f, Nogal);
            }
            V centro = (a + b + largo) / 2 + V.up * .045f;
            V traves = (b - a).normalized;
            void Franja(V x, V y) => p.Quad(centro - x - y, centro + x - y,
                centro + x + y, centro - x + y, Teal);
            Franja(traves * .38f, V.forward * 1.39f);
            Franja(traves * .99f, V.forward * .38f);
            p.Caja(new(s * 2.15f, 3.33f, 0), new(.28f, 1.04f, 4.33f), Marfil);
            foreach (float y in new[] { 2.81f, 3.85f })
                p.Palo(new(s * 2.17f, y, -2.95f), new(s * 2.17f, y, 2.95f), .11f, Madera);
            foreach (float z in new[] { -1.55f, 1.55f })
                p.Caja(new(s * 2.17f, 3.33f, z), new(.38f, 1.28f, .24f), Cuero);
        }
    }
}
