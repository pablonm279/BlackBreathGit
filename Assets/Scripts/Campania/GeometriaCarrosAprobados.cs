using System.IO;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Piezas = temblequecaravana.Piezas;

// Solo las cuatro carrocerias aprobadas; la base y ambos ejes siguen siendo
// procedurales y comunes. SQM1 almacena vertices cuantizados, color y normales
// de las maquetas de Blender, sin sus materiales, meshes sueltos ni luces.
internal sealed class GeometriaCarrosAprobados
{
    readonly byte[] datos;
    readonly int[] offsets;
    GeometriaCarrosAprobados(byte[] datos, int[] offsets)
    {
        this.datos = datos;
        this.offsets = offsets;
    }

    internal static GeometriaCarrosAprobados Cargar()
    {
        var asset = Resources.Load<TextAsset>("Caravana/CarrosSequito8a11");
        byte[] b = asset ? asset.bytes : null;
        int[] inicios = { -1, -1, -1, -1 };
        var vacio = new GeometriaCarrosAprobados(null, inicios);
        if (b == null || b.Length < 5 || b[0] != 'S' || b[1] != 'Q' || b[2] != 'M' || b[3] != '1' || b[4] != 4)
            return vacio;
        var candidato = new GeometriaCarrosAprobados(b, new[] { -1, -1, -1, -1 });
        using var lector = new BinaryReader(new MemoryStream(b, false));
        lector.BaseStream.Position = 5;
        for (int j = 0; j < 4; ++j)
        {
            if (lector.BaseStream.Position + 5 > b.Length) return vacio;
            int id = lector.ReadByte() - 8;
            int comienzo = (int)lector.BaseStream.Position;
            int nv = lector.ReadUInt16(), ni = lector.ReadUInt16();
            if (id < 0 || id >= 4 || candidato.offsets[id] >= 0 ||
                nv == 0 || nv > 4096 || ni == 0 || ni > 7500 || ni % 3 != 0 ||
                lector.BaseStream.Position + nv * 12L + ni * 2L > b.Length)
                return vacio;
            lector.BaseStream.Position += nv * 12L;
            for (int i = 0; i < ni; ++i)
                if (lector.ReadUInt16() >= nv) return vacio;
            candidato.offsets[id] = comienzo;
        }
        return lector.BaseStream.Position == b.Length ? candidato : vacio;
    }

    internal bool Tiene(int id) => id >= 8 && id < 12 && offsets[id - 8] >= 0;

    internal Mesh Montar(int id, Piezas p)
    {
        var m = p.Malla();
        if (!Tiene(id)) return m;
        var normales = new List<V>(m.normals);
        int indice = p.puntos.Count;
        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        using var lector = new BinaryReader(new MemoryStream(datos, false));
        lector.BaseStream.Position = offsets[id - 8];
        int nv = lector.ReadUInt16(), ni = lector.ReadUInt16();
        for (int i = 0; i < nv; ++i)
        {
            const float q = 1f / 1024f;
            p.puntos.Add(new V(lector.ReadInt16() * q, lector.ReadInt16() * q, lector.ReadInt16() * q));
            normales.Add(new V(lector.ReadSByte(), lector.ReadSByte(), lector.ReadSByte()).normalized);
            Color c = new Color32(lector.ReadByte(), lector.ReadByte(), lector.ReadByte(), 255);
            p.colores.Add(linear ? c.linear : c);
        }
        for (int i = 0; i < ni; ++i) p.caras.Add(indice + lector.ReadUInt16());
        m.SetVertices(p.puntos);
        m.SetNormals(normales);
        m.SetColors(p.colores);
        m.SetTriangles(p.caras, 0);
        return m;
    }
}
