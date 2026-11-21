using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor de los modificadores de equipo cargados a mano (Arma.modificadoresEquipo / Armadura.modificadoresEquipo):
// elegir modificador, nivel (T1-T4) y, si el modificador es "contra tag", el tag desde TagsCombate.Todos.
[CustomPropertyDrawer(typeof(ModArmaInstancia))]
public class ModArmaInstanciaDrawer : PropertyDrawer
{
    private static readonly string[] Niveles = { "T1", "T2", "T3", "T4" };

    private static bool HayAvisoTags
    {
        get { return TagsCombateValidacion.Faltantes.Count > 0; }
    }

    private static IReadOnlyList<ModificadorArmaDefinicion> Definiciones(SerializedProperty property)
    {
        bool esArmadura = property.serializedObject.targetObject is Armadura;
        return esArmadura ? CatalogoModificadoresArma.PositivosArmadura : CatalogoModificadoresArma.Positivos;
    }

    private static bool RequiereTag(SerializedProperty id)
    {
        ModificadorArmaDefinicion def = CatalogoModificadoresArma.Obtener(id.intValue);
        return def != null && def.RequiereTag;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float h = EditorGUIUtility.singleLineHeight;
        SerializedProperty id = property.FindPropertyRelative("id");
        SerializedProperty tag = property.FindPropertyRelative("tag");
        if (RequiereTag(id))
        {
            if (!TagsCombate.EsValido(tag.stringValue) || HayAvisoTags)
            {
                h += EditorGUIUtility.singleLineHeight * 2f + 2f;
            }
        }
        return h;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty id = property.FindPropertyRelative("id");
        SerializedProperty tier = property.FindPropertyRelative("tier");
        SerializedProperty tag = property.FindPropertyRelative("tag");

        EditorGUI.BeginProperty(position, label, property);

        Rect fila = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        bool requiereTag = RequiereTag(id);
        float wMod = requiereTag ? fila.width * 0.42f : fila.width * 0.80f;
        float wTier = fila.width * 0.14f;
        float wTag = fila.width - wMod - wTier - 4f;

        // Modificador
        IReadOnlyList<ModificadorArmaDefinicion> defs = Definiciones(property);
        List<string> nombres = new List<string> { "(elegir modificador)" };
        int seleccionado = 0;
        for (int i = 0; i < defs.Count; i++)
        {
            nombres.Add(defs[i].Nombre(0, 0) + " (" + defs[i].id + ")");
            if (defs[i].id == id.intValue) { seleccionado = i + 1; }
        }
        EditorGUI.BeginChangeCheck();
        int nuevo = EditorGUI.Popup(new Rect(fila.x, fila.y, wMod, fila.height), seleccionado, nombres.ToArray());
        if (EditorGUI.EndChangeCheck())
        {
            id.intValue = nuevo > 0 ? defs[nuevo - 1].id : 0;
            if (tier.intValue < 1) { tier.intValue = 1; }
            if (!RequiereTag(id)) { tag.stringValue = string.Empty; }
        }

        // Nivel
        int nivel = Mathf.Clamp(tier.intValue, 1, 4);
        EditorGUI.BeginChangeCheck();
        int nuevoNivel = EditorGUI.Popup(new Rect(fila.x + wMod + 2f, fila.y, wTier, fila.height), nivel - 1, Niveles) + 1;
        if (EditorGUI.EndChangeCheck() || tier.intValue != nivel) { tier.intValue = nuevoNivel; }

        // Tag (solo modificadores "contra tag")
        if (RequiereTag(id))
        {
            string actual = tag.stringValue;
            bool enLista = TagsCombate.EsValido(actual);
            List<string> opciones = new List<string> { "(elegir tag)" };
            opciones.AddRange(TagsCombate.Todos);
            int idx = enLista ? System.Array.IndexOf(TagsCombate.Todos, actual) + 1 : 0;
            if (!enLista && !string.IsNullOrEmpty(actual))
            {
                opciones.Add("⚠ " + actual + " (no esta en TagsCombate)");
                idx = opciones.Count - 1;
            }

            EditorGUI.BeginChangeCheck();
            int nuevoTag = EditorGUI.Popup(new Rect(fila.x + wMod + wTier + 4f, fila.y, wTag, fila.height), idx, opciones.ToArray());
            if (EditorGUI.EndChangeCheck() && nuevoTag >= 1 && nuevoTag <= TagsCombate.Todos.Length)
            {
                tag.stringValue = TagsCombate.Todos[nuevoTag - 1];
            }

            float yAviso = fila.y + EditorGUIUtility.singleLineHeight + 2f;
            if (!enLista)
            {
                EditorGUI.HelpBox(new Rect(position.x, yAviso, position.width, EditorGUIUtility.singleLineHeight * 2f),
                    "Sin tag valido: este modificador no tendra efecto hasta elegir uno.", MessageType.Warning);
            }
            else if (HayAvisoTags)
            {
                EditorGUI.HelpBox(new Rect(position.x, yAviso, position.width, EditorGUIUtility.singleLineHeight * 2f),
                    "Faltan en TagsCombate.Todos tags usados por unidades: " + string.Join(", ", TagsCombateValidacion.Faltantes.ToArray()),
                    MessageType.Warning);
            }
        }

        EditorGUI.EndProperty();
    }
}

// Recordatorio de mantenimiento: compara los tags usados por las unidades (prefabs) con TagsCombate.Todos.
// Si una unidad usa un tag que no esta en la lista central, avisa en consola (al abrir el editor y al cambiar prefabs),
// en el selector de tag y con el menu Tools/Modificadores de Equipo/Verificar tags de unidades.
[InitializeOnLoad]
public static class TagsCombateValidacion
{
    private const string ClaveSesion = "TagsCombateValidacion.revisado";
    private const string ClaveUltimoAviso = "TagsCombateValidacion.ultimoAviso";

    private static List<string> faltantes = new List<string>();
    private static bool calculado;

    // Tags usados por alguna unidad que NO estan en TagsCombate.Todos.
    public static List<string> Faltantes
    {
        get
        {
            if (!calculado) { Recalcular(); }
            return faltantes;
        }
    }

    static TagsCombateValidacion()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool(ClaveSesion, false)) { return; }
            SessionState.SetBool(ClaveSesion, true);
            Verificar(false);
        };
    }

    [MenuItem("Tools/Modificadores de Equipo/Verificar tags de unidades")]
    public static void VerificarMenu()
    {
        Verificar(true);
    }

    public static void Verificar(bool informarSiOk)
    {
        Recalcular();
        if (faltantes.Count == 0)
        {
            if (informarSiOk) { Debug.Log("Tags de unidades: todos estan en TagsCombate.Todos."); }
            SessionState.SetString(ClaveUltimoAviso, string.Empty);
            return;
        }

        string lista = string.Join(", ", faltantes.ToArray());
        if (!informarSiOk && SessionState.GetString(ClaveUltimoAviso, string.Empty) == lista) { return; }
        SessionState.SetString(ClaveUltimoAviso, lista);
        Debug.LogWarning("Tags de unidades que faltan en TagsCombate.Todos (modificadores 'contra tag' de armas/armaduras): "
            + lista + ". Agregarlos en Assets/Scripts/Equipo/Procedural/TagsCombate.cs.");
    }

    private static void Recalcular()
    {
        calculado = true;
        HashSet<string> usados = new HashSet<string>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        for (int i = 0; i < guids.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (prefab == null) { continue; }
            Unidad[] unidades = prefab.GetComponentsInChildren<Unidad>(true);
            for (int u = 0; u < unidades.Length; u++)
            {
                if (unidades[u].tags == null) { continue; }
                for (int t = 0; t < unidades[u].tags.Count; t++)
                {
                    string tag = unidades[u].tags[t];
                    if (!string.IsNullOrEmpty(tag)) { usados.Add(tag); }
                }
            }
        }

        faltantes = usados.Where(t => !TagsCombate.EsValido(t)).OrderBy(t => t, System.StringComparer.Ordinal).ToList();
    }
}

// Vuelve a revisar cuando cambian prefabs (un solo chequeo por tanda de importacion).
public class TagsCombatePostprocesador : AssetPostprocessor
{
    private static bool pendiente;

    private static void OnPostprocessAllAssets(string[] importados, string[] borrados, string[] movidos, string[] movidosDesde)
    {
        if (pendiente || !importados.Any(p => p.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase))) { return; }
        pendiente = true;
        EditorApplication.delayCall += () =>
        {
            pendiente = false;
            TagsCombateValidacion.Verificar(false);
        };
    }
}
