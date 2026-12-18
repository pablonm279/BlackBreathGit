using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Herramienta de Editor del Alabardero (IDClase 7). Sigue Editor/GenerarItemsClasesFaltantes.cs:
// no escribe .prefab a mano, deja que Unity serialice via AssetDatabase/PrefabUtility.
//
// Tools > Alabardero > Generar recursos del Alabardero
//   1) Items: Alabarda (Comun, arma inicial) + 2 Infrecuentes + Raro + Epico, y Brigantina (Comun, armadura inicial)
//      + 2 Infrecuentes + Raro + Epico. Todos con IDClases {7}. Las mejoras +1..+3 las aplica el Herrero.
//   2) Prefab de batalla: copia de UnidadCaballero en Resources/Alabardero/UnidadAlabardero con el script
//      cambiado a ClaseAlabardero (conserva todos los campos de Unidad). Arte del Caballero = PROVISORIO.
//   3) Refresca el ItemDatabase.
// Tools > Alabardero > Reasignar arte del Alabardero
//   Vuelve a asignar poses, retrato e iconos de items desde las rutas fijas (ver RutasArte) cuando llegue el arte.
// Las dos opciones se pueden correr varias veces: no duplican ni pisan items existentes.
public static class GenerarRecursosAlabardero
{
  const string MenuRoot = "Tools/Alabardero/";
  const string CarpetaArmas = "Assets/Scripts/Clases/Alabardero/_ItemsExclusivos/Armas";
  const string CarpetaArmaduras = "Assets/Scripts/Clases/Alabardero/_ItemsExclusivos/Armaduras";
  const string CarpetaIconosItems = "Assets/Scripts/Clases/Alabardero/_ItemsExclusivos/Iconos";
  const string CarpetaResources = "Assets/Resources/Alabardero";
  const string CarpetaPoses = "Assets/Resources/Alabardero/Poses";
  const string PrefabUnidadPath = "Assets/Resources/Alabardero/UnidadAlabardero.prefab";
  const string RetratoPath = "Assets/Resources/Alabardero/alabardero_retrato.png";
  const string PlantillaUnidad = "Assets/Scripts/Clases/Caballero/UnidadCaballero.prefab";
  // Iconos PROVISORIOS de items: los del Mandoble y la Coraza base.
  const string PlantillaIconoArma = "Assets/Scripts/Clases/Caballero/_ItemsExclusivos/Armas/Mandoble/_Mandobles Base/armaMandoble.prefab";
  const string PlantillaIconoArmadura = "Assets/Scripts/Clases/Caballero/_ItemsExclusivos/Armaduras/Coraza/_CorazaBase/armaduraCoraza.prefab";

  struct DatosItem
  {
    public string archivo, nombre, descripcion;
    public int rareza, precio, reqFue, reqAgi;
    public int fuerza, agi, iniciativa, valMax, hpMax, armadura, defensa, tsFort, tsRefl, tsMental, resRayo;
    public int reduccionCritRecibido, sangradoProb, sangradoStacks;
  }

  static readonly DatosItem[] Armas =
  {
    new DatosItem { archivo = "armaAlabarda", nombre = "Alabarda", descripcion = "Asta larga, punta y hacha.", rareza = 0, precio = 55, reqFue = 3 },
    new DatosItem { archivo = "armaAlabardaBlasonada", nombre = "Alabarda Blasonada", descripcion = "Lleva el escudo familiar pintado en el asta.", rareza = 1, precio = 165, reqFue = 3, fuerza = 1, valMax = 1 },
    new DatosItem { archivo = "armaAlabardaDeGala", nombre = "Alabarda de Gala", descripcion = "Pensada para desfiles, afilada para todo lo demas.", rareza = 1, precio = 170, reqFue = 3, iniciativa = 2, tsMental = 1 },
    new DatosItem { archivo = "armaAlabardaDelGanchoLargo", nombre = "Alabarda del Gancho Largo", descripcion = "Su gancho trasero abre heridas que no cierran solas.", rareza = 2, precio = 260, reqFue = 4, fuerza = 2, sangradoProb = 25, sangradoStacks = 2 },
    new DatosItem { archivo = "armaAlabardaDelLinaje", nombre = "Alabarda del Linaje", descripcion = "Siete generaciones la empuñaron.", rareza = 3, precio = 400, reqFue = 5, fuerza = 2, valMax = 1, defensa = 1, iniciativa = 2 },
  };

  static readonly DatosItem[] Armaduras =
  {
    // Entre la Coraza (Armadura 5, Fue 3, -2 Res. Rayo, 85) y el Gambeson (Armadura 1, Agi 3, 45).
    new DatosItem { archivo = "armaduraBrigantina", nombre = "Brigantina", descripcion = "Placas remachadas bajo tela fina.", rareza = 0, precio = 65, reqFue = 3, armadura = 3, resRayo = -1 },
    new DatosItem { archivo = "armaduraBrigantinaRemachada", nombre = "Brigantina Remachada", descripcion = "Mas remaches de los necesarios.", rareza = 1, precio = 165, reqFue = 3, armadura = 3, hpMax = 6, resRayo = -1 },
    new DatosItem { archivo = "armaduraBrigantinaDeTerciopelo", nombre = "Brigantina de Terciopelo", descripcion = "Terciopelo carmesi sobre acero.", rareza = 1, precio = 170, reqFue = 3, armadura = 3, tsMental = 2, resRayo = -1 },
    new DatosItem { archivo = "armaduraBrigantinaDelCuadro", nombre = "Brigantina del Cuadro", descripcion = "Forjada para sostener la formacion.", rareza = 2, precio = 260, reqFue = 4, armadura = 4, defensa = 1, reduccionCritRecibido = 10, resRayo = -1 },
    new DatosItem { archivo = "armaduraBrigantinaDelHeredero", nombre = "Brigantina del Heredero", descripcion = "Hecha a medida para el primogenito.", rareza = 3, precio = 400, reqFue = 4, armadura = 4, valMax = 1, hpMax = 8, tsFort = 2 },
  };

  // Poses: archivo en Resources/Alabardero/Poses -> campo. Si el archivo no existe se conserva la pose actual.
  static readonly string[,] PosesControlador =
  {
    { "alabardero_idle", "poseIdle" },
    { "alabardero_atento", "poseTurnoActivo" },
    { "alabardero_mover", "poseMover" },
    { "alabardero_atacar", "poseAtacar" },
    { "alabardero_habilidad", "poseHabilidad" },
  };

  static readonly string[,] PosesClase =
  {
    { "alabardero_firme", "Pose_Firme" },
    { "alabardero_zona_control", "Pose_ZonaControl" },
    { "alabardero_fanfarronear", "Pose_Fanfarronear" },
    { "alabardero_golpe_asta", "Pose_GolpeDeAsta" },
    { "alabardero_paso_al_costado", "Pose_PasoAlCostado" },
  };

  [MenuItem(MenuRoot + "Generar recursos del Alabardero")]
  public static void GenerarTodo()
  {
    EnsureFolder(CarpetaArmas);
    EnsureFolder(CarpetaArmaduras);
    EnsureFolder(CarpetaIconosItems);
    EnsureFolder(CarpetaPoses);

    int creados = 0;
    foreach (DatosItem d in Armas) { if (CrearArma(d)) { creados++; } }
    foreach (DatosItem d in Armaduras) { if (CrearArmadura(d)) { creados++; } }
    bool prefabOk = CrearPrefabUnidad();
    ReasignarArteInterno();

    AssetDatabase.SaveAssets();
    AssetDatabase.Refresh();
    ItemDatabaseTools.CreateOrRefreshItemDatabase();

    EditorUtility.DisplayDialog("Alabardero",
      "Items nuevos: " + creados + " (los existentes no se tocan).\n" +
      "Prefab de batalla: " + (prefabOk ? PrefabUnidadPath : "ERROR, ver la consola") + ".\n" +
      "ItemDatabase refrescada.\n\nEl arte que falte queda PROVISORIO (Caballero / Mandoble / Coraza).",
      "OK");
  }

  [MenuItem(MenuRoot + "Reasignar arte del Alabardero")]
  public static void ReasignarArte()
  {
    ReasignarArteInterno();
    AssetDatabase.SaveAssets();
    AssetDatabase.Refresh();
    Debug.Log("[Alabardero] Arte reasignado desde " + CarpetaPoses + ", " + RetratoPath + " y " + CarpetaIconosItems + ".");
  }

  // ------------------------------------------------------------------ Items
  static bool CrearArma(DatosItem d)
  {
    string path = CarpetaArmas + "/" + d.archivo + ".prefab";
    if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) { return false; }

    GameObject go = new GameObject(d.archivo);
    armaAlabarda arma = go.AddComponent<armaAlabarda>();
    CargarComunes(arma, d);
    arma.requisitoFue = d.reqFue;
    arma.requisitoAgi = d.reqAgi;
    arma.buffFuerza = d.fuerza;
    arma.buffAgi = d.agi;
    arma.buffIniciativa = d.iniciativa;
    arma.buffValMax = d.valMax;
    arma.buffhpMax = d.hpMax;
    arma.buffDefensa = d.defensa;
    arma.buffTSFortaleza = d.tsFort;
    arma.buffTSReflejo = d.tsRefl;
    arma.buffTSMental = d.tsMental;
    arma.buffResRayo = d.resRayo;
    if (d.sangradoProb > 0)
    {
      arma.debuffsImpactoArma = new List<DebuffImpactoArmaData>
      {
        new DebuffImpactoArmaData { nombreDebuff = "Desgarro", probabilidadAplicar = d.sangradoProb, duracionRondas = 2, requiereTiradaSalvacion = false, stacksSangrado = d.sangradoStacks }
      };
    }
    arma.imItem = IconoItem(d.archivo, PlantillaIconoArma);

    GameObject hijo = new GameObject("HabilidadAtaque");
    hijo.transform.SetParent(go.transform);
    arma.habilidadAtaque = hijo.AddComponent<AtaqueAlabarda>();

    PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    Debug.Log("[Alabardero] Generado: " + path);
    return true;
  }

  static bool CrearArmadura(DatosItem d)
  {
    string path = CarpetaArmaduras + "/" + d.archivo + ".prefab";
    if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) { return false; }

    GameObject go = new GameObject(d.archivo);
    armaduraBrigantina armadura = go.AddComponent<armaduraBrigantina>();
    CargarComunes(armadura, d);
    armadura.requisitoFue = d.reqFue;
    armadura.requisitoAgi = d.reqAgi;
    armadura.buffFuerza = d.fuerza;
    armadura.buffAgi = d.agi;
    armadura.buffIniciativa = d.iniciativa;
    armadura.buffValMax = d.valMax;
    armadura.buffhpMax = d.hpMax;
    armadura.buffArmadura = d.armadura;
    armadura.buffDefensa = d.defensa;
    armadura.buffTSFortaleza = d.tsFort;
    armadura.buffTSReflejo = d.tsRefl;
    armadura.buffTSMental = d.tsMental;
    armadura.buffResRayo = d.resRayo;
    armadura.reduccionDanioCriticoRecibidoPorcentaje = d.reduccionCritRecibido;
    armadura.imItem = IconoItem(d.archivo, PlantillaIconoArmadura);

    PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    Debug.Log("[Alabardero] Generado: " + path);
    return true;
  }

  static void CargarComunes(Item item, DatosItem d)
  {
    item.sNombreItem = d.nombre; // clave en español: ItemsAlabarderoTextos la localiza en Awake
    item.itemDescripcion = d.descripcion;
    item.iRareza = d.rareza;
    item.nivelMejora = 0;
    item.iPrecio = d.precio;
    item.IDClasesQuePuedenUsarEsteItem = new List<int> { 7 }; // 7 = Alabardero
  }

  // Icono propio en Iconos/<archivo>.png; si no esta, el de la plantilla (PROVISORIO).
  static Sprite IconoItem(string archivo, string plantilla)
  {
    Sprite propio = AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaIconosItems + "/" + archivo + ".png");
    if (propio != null) { return propio; }
    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(plantilla);
    Item item = prefab != null ? prefab.GetComponent<Item>() : null;
    return item != null ? item.imItem : null;
  }

  // ------------------------------------------------------------------ Prefab de batalla
  static bool CrearPrefabUnidad()
  {
    EnsureFolder(CarpetaResources);
    if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabUnidadPath) == null)
    {
      if (AssetDatabase.LoadAssetAtPath<GameObject>(PlantillaUnidad) == null || !AssetDatabase.CopyAsset(PlantillaUnidad, PrefabUnidadPath))
      {
        Debug.LogError("[Alabardero] No se pudo copiar '" + PlantillaUnidad + "' a '" + PrefabUnidadPath + "'.");
        return false;
      }
      AssetDatabase.ImportAsset(PrefabUnidadPath);
    }

    MonoScript scriptClase = BuscarMonoScript(typeof(ClaseAlabardero));
    if (scriptClase == null)
    {
      Debug.LogError("[Alabardero] No se encontro el MonoScript de ClaseAlabardero.");
      return false;
    }

    GameObject raiz = PrefabUtility.LoadPrefabContents(PrefabUnidadPath);
    try
    {
      Unidad unidad = raiz.GetComponent<Unidad>();
      if (unidad == null)
      {
        Debug.LogError("[Alabardero] El prefab copiado no tiene Unidad en la raiz.");
        return false;
      }

      if (!(unidad is ClaseAlabardero))
      {
        // Cambia el script del componente conservando el mismo componente (mismos campos de Unidad y
        // todas las referencias de otros componentes hacia el). Los campos propios del Caballero se descartan.
        SerializedObject so = new SerializedObject(unidad);
        so.FindProperty("m_Script").objectReferenceValue = scriptClase;
        so.ApplyModifiedPropertiesWithoutUndo();
      }

      ClaseAlabardero alabardero = raiz.GetComponent<ClaseAlabardero>();
      if (alabardero == null)
      {
        Debug.LogError("[Alabardero] No se pudo cambiar el script a ClaseAlabardero.");
        return false;
      }

      alabardero.uNombre = "Alabardero";
      raiz.name = "UnidadAlabardero";
      PrefabUtility.SaveAsPrefabAsset(raiz, PrefabUnidadPath);
      return true;
    }
    finally
    {
      PrefabUtility.UnloadPrefabContents(raiz);
    }
  }

  static MonoScript BuscarMonoScript(Type tipo)
  {
    foreach (string guid in AssetDatabase.FindAssets(tipo.Name + " t:MonoScript"))
    {
      MonoScript ms = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
      if (ms != null && ms.GetClass() == tipo) { return ms; }
    }
    return null;
  }

  // ------------------------------------------------------------------ Arte
  static void ReasignarArteInterno()
  {
    // Iconos de items
    foreach (DatosItem d in Armas) { AsignarIconoItem(CarpetaArmas + "/" + d.archivo + ".prefab", d.archivo); }
    foreach (DatosItem d in Armaduras) { AsignarIconoItem(CarpetaArmaduras + "/" + d.archivo + ".prefab", d.archivo); }

    // Poses y retrato del prefab de batalla
    if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabUnidadPath) == null) { return; }
    GameObject raiz = PrefabUtility.LoadPrefabContents(PrefabUnidadPath);
    try
    {
      ClaseAlabardero alabardero = raiz.GetComponent<ClaseAlabardero>();
      UnidadPoseController poses = raiz.GetComponent<UnidadPoseController>();
      bool cambio = false;

      if (poses != null)
      {
        SerializedObject soPoses = new SerializedObject(poses);
        for (int i = 0; i < PosesControlador.GetLength(0); i++)
        {
          cambio |= AsignarSprite(soPoses, PosesControlador[i, 1], CarpetaPoses + "/" + PosesControlador[i, 0] + ".png");
        }
        soPoses.ApplyModifiedPropertiesWithoutUndo();
      }

      if (alabardero != null)
      {
        SerializedObject soClase = new SerializedObject(alabardero);
        for (int i = 0; i < PosesClase.GetLength(0); i++)
        {
          cambio |= AsignarSprite(soClase, PosesClase[i, 1], CarpetaPoses + "/" + PosesClase[i, 0] + ".png");
        }
        cambio |= AsignarSprite(soClase, "uRetrato", RetratoPath);
        soClase.ApplyModifiedPropertiesWithoutUndo();

        Sprite idle = AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaPoses + "/alabardero_idle.png");
        if (idle != null && alabardero.uImage != null)
        {
          alabardero.uImage.sprite = idle;
          cambio = true;
        }
      }

      if (cambio) { PrefabUtility.SaveAsPrefabAsset(raiz, PrefabUnidadPath); }
    }
    finally
    {
      PrefabUtility.UnloadPrefabContents(raiz);
    }
  }

  static bool AsignarSprite(SerializedObject so, string campo, string ruta)
  {
    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    SerializedProperty prop = so.FindProperty(campo);
    if (sprite == null || prop == null || prop.objectReferenceValue == sprite) { return false; }
    prop.objectReferenceValue = sprite;
    return true;
  }

  // El arte de Iconos/ viene sin marco: se compone sobre el fondo de rareza como el resto de los items
  // (ItemIconGeneratorTools, salida en Assets/Generated/ItemIcons). Sin config de iconos, queda el arte solo.
  static void AsignarIconoItem(string prefabPath, string archivo)
  {
    Sprite propio = AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaIconosItems + "/" + archivo + ".png");
    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
    Item item = prefab != null ? prefab.GetComponent<Item>() : null;
    if (propio == null || item == null) { return; }
    Sprite icono = ItemIconGeneratorTools.GenerarIconoConMarcoRareza(item, propio, "Alabardero_" + archivo);
    if (icono == null) { icono = propio; }
    if (item.imItem == icono) { return; }
    item.imItem = icono;
    EditorUtility.SetDirty(item);
    EditorUtility.SetDirty(prefab);
  }

  static void EnsureFolder(string folderPath)
  {
    if (AssetDatabase.IsValidFolder(folderPath)) { return; }
    string[] parts = folderPath.Split('/');
    string current = parts[0];
    for (int i = 1; i < parts.Length; i++)
    {
      string next = current + "/" + parts[i];
      if (!AssetDatabase.IsValidFolder(next)) { AssetDatabase.CreateFolder(current, parts[i]); }
      current = next;
    }
  }
}
