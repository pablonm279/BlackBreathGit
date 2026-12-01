using System.IO;
using UnityEditor;
using UnityEngine;

// Genera Assets/Resources/Bestiario/BestiarioCatalogo.asset a partir de los prefabs enemigos.
// Volver a correrlo cuando se agregue un enemigo nuevo (conserva el asset, reemplaza las entradas).
public static class BestiarioCatalogoGenerador
{
    private const string CarpetaPrefabs = "Assets/Prefabs/Prefabs NPC";
    private const string RutaAsset = "Assets/Resources/Bestiario/BestiarioCatalogo.asset";

    [MenuItem("Tools/Bestiario/Generar catalogo")]
    public static void Generar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(RutaAsset));
        BestiarioCatalogo catalogo = AssetDatabase.LoadAssetAtPath<BestiarioCatalogo>(RutaAsset);
        if (catalogo == null)
        {
            catalogo = ScriptableObject.CreateInstance<BestiarioCatalogo>();
            AssetDatabase.CreateAsset(catalogo, RutaAsset);
        }

        catalogo.entradas.Clear();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { CarpetaPrefabs });
        foreach (string guid in guids)
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            string nombrePrefab = Path.GetFileNameWithoutExtension(ruta);
            if (!EsEnemigoCatalogable(ruta, nombrePrefab))
            {
                continue;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            Unidad unidad = prefab != null ? prefab.GetComponent<Unidad>() : null;
            if (unidad == null)
            {
                continue;
            }

            SerializedObject so = new SerializedObject(unidad);
            float vida = Num(so, "at_maxHP");

            BestiarioCatalogo.Entrada entrada = new BestiarioCatalogo.Entrada
            {
                id = nombrePrefab,
                nombre = string.IsNullOrWhiteSpace(unidad.uNombre) ? nombrePrefab : unidad.uNombre,
                categoria = ObtenerCategoria(ruta),
                retrato = unidad.uRetrato,
                ilustracion = unidad.uImage != null ? unidad.uImage.sprite : null,
                vida = vida,
                iniciativa = Num(so, "at_iniciativa"),
                puntosAccion = Num(so, "at_maxAccionP"),
                defensa = Num(so, "at_Defensa"),
                tsFortaleza = Num(so, "at_TSFortaleza"),
                tsReflejos = Num(so, "at_TSReflejos"),
                tsMental = Num(so, "at_TSMental"),
                armadura = Num(so, "at_Armadura"),
                resFuego = Num(so, "at_ResFuego"),
                resHielo = Num(so, "at_ResHielo"),
                resRayo = Num(so, "at_ResRayo"),
                resAcido = Num(so, "at_ResAcido"),
                resArcano = Num(so, "at_ResArcano"),
                resNecro = Num(so, "at_ResNecro"),
                resDivino = Num(so, "at_ResDivino"),
                resMagicaPct = unidad.resistenciaMagicaPorcentaje,
                resEstadosPct = unidad.resistenciaEstadosPorcentaje,
                volador = unidad.unidadVoladora,
                etereo = unidad.esEtereo,
                inmuneCeguera = unidad.inmunidad_Ceguera,
                inmuneOscuridad = unidad.inmunidad_Oscuridad,
                inmuneTrampas = unidad.inmunidad_Trampas,
                fuerza = Num(so, "at_CarFuerza"),
                agilidad = Num(so, "at_CarAgilidad"),
                poder = Num(so, "at_CarPoder")
            };
            if (unidad.tags != null)
            {
                entrada.tags.AddRange(unidad.tags);
            }

            // Estos prefabs tienen en uImage un sprite provisorio (el del Rufian con Ballesta): usar su idle propio.
            string rutaIdle = null;
            if (nombrePrefab == "Caníbal Kale'Tav")
                rutaIdle = Path.GetDirectoryName(ruta).Replace('\\', '/') + "/Canibalimagen.png";
            else if (nombrePrefab == "Lancero Kale'Tav")
                rutaIdle = Path.GetDirectoryName(ruta).Replace('\\', '/') + "/lancerosalvaje.png";
            if (rutaIdle != null)
            {
                Sprite idle = AssetDatabase.LoadAssetAtPath<Sprite>(rutaIdle);
                if (idle != null)
                    entrada.ilustracion = idle;
            }

            catalogo.entradas.Add(entrada);
        }

        catalogo.entradas.Sort((a, b) =>
        {
            int ca = System.Array.IndexOf(BestiarioCategorias.Orden, a.categoria);
            int cb = System.Array.IndexOf(BestiarioCategorias.Orden, b.categoria);
            int cmp = ca.CompareTo(cb);
            return cmp != 0 ? cmp : string.CompareOrdinal(a.nombre, b.nombre);
        });

        EditorUtility.SetDirty(catalogo);
        AssetDatabase.SaveAssets();
        Debug.Log("[Bestiario] Catalogo generado con " + catalogo.entradas.Count + " enemigos en " + RutaAsset);
    }

    private static float Num(SerializedObject so, string campo)
    {
        SerializedProperty propiedad = so.FindProperty(campo);
        return propiedad != null ? propiedad.floatValue : 0f;
    }

    private static bool EsEnemigoCatalogable(string ruta, string nombre)
    {
        string r = ruta.Replace('\\', '/');
        if (r.Contains("/ALIADOS/") || r.Contains("/_OBJETOSDeBatalla/"))
        {
            return false;
        }

        return !nombre.StartsWith("GO", System.StringComparison.Ordinal)
            && !nombre.StartsWith("Proyectil", System.StringComparison.Ordinal)
            && !nombre.StartsWith("vfx", System.StringComparison.OrdinalIgnoreCase)
            && !nombre.Contains("Tutorial")
            && !nombre.Contains("Prueba");
    }

    private static string ObtenerCategoria(string ruta)
    {
        string r = ruta.Replace('\\', '/');
        if (r.Contains("/BANDIDOS/")) return BestiarioCategorias.Bandidos;
        if (r.Contains("/CORROMPIDOS/")) return BestiarioCategorias.Corrompidos;
        if (r.Contains("/SUBTERRANEOS/")) return BestiarioCategorias.Subterraneos;
        if (r.Contains("/VENGADORES DE KADRYN/")) return BestiarioCategorias.Vengadores;
        if (r.Contains("/ZONA - Bosque de los Lamentos/")) return BestiarioCategorias.BosqueLamentos;
        if (r.Contains("/Kale'Tav/")) return BestiarioCategorias.KaleTav;
        if (r.Contains("/Salvajes/")) return BestiarioCategorias.Salvajes;
        if (r.Contains("/Espectros de Escarcha/")) return BestiarioCategorias.Escarcha;
        if (r.Contains("/ZONA - Nedukazal/")) return BestiarioCategorias.Zarkil;
        return BestiarioCategorias.Otros;
    }
}
