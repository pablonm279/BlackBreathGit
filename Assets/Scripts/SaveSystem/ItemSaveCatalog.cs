using System;
using System.Globalization;
using System.Text;
using UnityEngine;

public static class ItemSaveCatalog
{
  public static ItemDatabase GetRuntimeItemDatabase(CampaignManager campaignManager)
  {
    if (campaignManager == null)
    {
      return null;
    }

    if (campaignManager.scSequitoMercaderes != null)
    {
      ItemDatabase database = campaignManager.scSequitoMercaderes.GetItemDatabase();
      if (database != null)
      {
        return database;
      }
    }

    if (campaignManager.scMenuSequito != null && campaignManager.scMenuSequito.Sequito003Mercaderes != null)
    {
      SequitoMercaderes mercaderesPrefab = campaignManager.scMenuSequito.Sequito003Mercaderes.GetComponent<SequitoMercaderes>();
      if (mercaderesPrefab != null)
      {
        return mercaderesPrefab.GetItemDatabase();
      }
    }

    return null;
  }

  // Las mejoras del Herrero se guardan como sufijo del id ("<id>~H2"); los ids sin sufijo siguen siendo validos.
  private const string MarcaHerrero = "~H";
  // La mejora del rasgo Herencia va antes que la del Herrero ("<id>~M2~H1").
  private const string MarcaHerencia = "~M";

  public static string ResolveItemId(Item item, ItemDatabase database)
  {
    string baseId = ResolveBaseItemId(item, database);
    if (item != null && item.mejoraHerencia > 0 && !string.IsNullOrEmpty(baseId))
    {
      baseId += MarcaHerencia + item.mejoraHerencia;
    }

    if (item != null && item.mejorasHerrero > 0 && !string.IsNullOrEmpty(baseId))
    {
      return baseId + MarcaHerrero + item.mejorasHerrero;
    }

    return baseId;
  }

  private static string SepararMejoras(string itemId, string prefijo, int maximo, out int mejoras)
  {
    mejoras = 0;
    if (string.IsNullOrEmpty(itemId))
    {
      return itemId;
    }

    int marca = itemId.LastIndexOf(prefijo, StringComparison.Ordinal);
    if (marca <= 0)
    {
      return itemId;
    }

    int valor;
    if (!int.TryParse(itemId.Substring(marca + prefijo.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out valor))
    {
      return itemId;
    }

    mejoras = Mathf.Clamp(valor, 0, maximo);
    return itemId.Substring(0, marca);
  }

  // Id sin los sufijos de mejora: es el que deben usar los generadores procedurales como item base.
  public static string ResolveBaseItemId(Item item, ItemDatabase database)
  {
    // Armas procedurales: el id guardado lleva codificados los modificadores generados.
    if (item is Arma armaProcedural
      && armaProcedural.procedural != null
      && !string.IsNullOrEmpty(armaProcedural.procedural.baseItemId))
    {
      string codigo = GeneradorArmasProcedurales.Codificar(armaProcedural.procedural);
      item.SetPersistentItemId(codigo);
      return codigo;
    }

    // Armaduras con modificadores procedurales: mismo codigo que las armas.
    if (item is Armadura armaduraProcedural
      && armaduraProcedural.procedural != null
      && !string.IsNullOrEmpty(armaduraProcedural.procedural.baseItemId))
    {
      string codigoArmadura = GeneradorArmasProcedurales.Codificar(armaduraProcedural.procedural);
      item.SetPersistentItemId(codigoArmadura);
      return codigoArmadura;
    }

    // Accesorios con modificadores procedurales: mismo codigo que las armas y armaduras.
    if (item is Accesorio accesorioProcedural
      && accesorioProcedural.procedural != null
      && !string.IsNullOrEmpty(accesorioProcedural.procedural.baseItemId))
    {
      string codigoAccesorio = GeneradorArmasProcedurales.Codificar(accesorioProcedural.procedural);
      item.SetPersistentItemId(codigoAccesorio);
      return codigoAccesorio;
    }

    if (item == null || database == null || database.items == null)
    {
      return string.Empty;
    }

    string currentId = item.GetPersistentItemId();
    if (!string.IsNullOrWhiteSpace(currentId))
    {
      return currentId;
    }

    for (int i = 0; i < database.items.Count; i++)
    {
      ItemDatabaseEntry entry = database.items[i];
      if (entry == null || entry.prefab == null)
      {
        continue;
      }

      if (!ItemMatchesEntry(item, entry.prefab))
      {
        continue;
      }

      item.SetPersistentItemId(entry.id);
      return entry.id;
    }

    ItemDatabaseEntry relaxedEntry = FindBestRelaxedMatch(item, database);
    if (relaxedEntry != null)
    {
      item.SetPersistentItemId(relaxedEntry.id);
      return relaxedEntry.id;
    }

    return string.Empty;
  }

  public static Item InstantiateItemById(string itemId, ItemDatabase database)
  {
    int mejorasHerrero;
    int mejoraHerencia;
    string idBase = SepararMejoras(itemId, MarcaHerrero, HerreriaMejoras.MaxMejorasPorItem, out mejorasHerrero);
    idBase = SepararMejoras(idBase, MarcaHerencia, HerreriaMejoras.NivelMaximo, out mejoraHerencia);
    Item item = InstantiateBaseItemById(idBase, database);
    if (item != null && mejoraHerencia > 0)
    {
      CampaignManager.AplicarNivelMejoraHerencia(item, mejoraHerencia);
    }

    if (item != null && mejorasHerrero > 0)
    {
      HerreriaMejoras.Reaplicar(item, mejorasHerrero);
    }

    Item.AplicarTopeAtributos(item); // items guardados con +3 o mas quedan en +2
    return item;
  }

  private static Item InstantiateBaseItemById(string itemId, ItemDatabase database)
  {
    if (string.IsNullOrWhiteSpace(itemId) || database == null)
    {
      return null;
    }

    if (GeneradorArmasProcedurales.EsCodigoProcedural(itemId))
    {
      ArmaProceduralData dataProcedural = GeneradorArmasProcedurales.Decodificar(itemId);
      if (dataProcedural == null)
      {
        return null;
      }

      ItemDatabaseEntry entryBase = database.BuscarPorId(dataProcedural.baseItemId);
      if (entryBase != null && entryBase.prefab is Armadura)
      {
        return GeneradorArmadurasProcedurales.Instanciar(database, dataProcedural);
      }

      if (entryBase != null && entryBase.prefab is Accesorio)
      {
        return GeneradorAccesoriosProcedurales.Instanciar(database, dataProcedural);
      }

      return GeneradorArmasProcedurales.Instanciar(database, dataProcedural);
    }

    ItemDatabaseEntry entry = database.BuscarPorId(itemId);
    if (entry == null || entry.prefab == null)
    {
      return null;
    }

    Item instancia = UnityEngine.Object.Instantiate(entry.prefab);
    instancia.SetPersistentItemId(entry.id);
    return instancia;
  }

  private static bool ItemMatchesEntry(Item instance, Item prefab)
  {
    if (instance == null || prefab == null)
    {
      return false;
    }

    if (instance.GetType() != prefab.GetType())
    {
      return false;
    }

    if (!string.Equals(instance.sNombreItem, prefab.sNombreItem, StringComparison.Ordinal))
    {
      return false;
    }

    if (instance.iRareza != prefab.iRareza)
    {
      return false;
    }

    if (instance.nivelMejora != prefab.nivelMejora)
    {
      return false;
    }

    if (instance.IDEfectoEspecial != prefab.IDEfectoEspecial)
    {
      return false;
    }

    return instance.iPrecio == prefab.iPrecio;
  }

  private static ItemDatabaseEntry FindBestRelaxedMatch(Item instance, ItemDatabase database)
  {
    if (instance == null || database == null || database.items == null)
    {
      return null;
    }

    ItemDatabaseEntry bestEntry = null;
    int bestScore = int.MinValue;
    string normalizedInstanceName = NormalizeItemName(instance.sNombreItem);

    for (int i = 0; i < database.items.Count; i++)
    {
      ItemDatabaseEntry entry = database.items[i];
      if (entry == null || entry.prefab == null)
      {
        continue;
      }

      int score = ScoreRelaxedMatch(instance, entry.prefab, normalizedInstanceName);
      if (score > bestScore)
      {
        bestScore = score;
        bestEntry = entry;
      }
    }

    return bestScore > 0 ? bestEntry : null;
  }

  private static int ScoreRelaxedMatch(Item instance, Item prefab, string normalizedInstanceName)
  {
    if (!IsSameItemCategory(instance, prefab))
    {
      return int.MinValue;
    }

    if (instance.iRareza != prefab.iRareza)
    {
      return int.MinValue;
    }

    if (instance.nivelMejora != prefab.nivelMejora)
    {
      return int.MinValue;
    }

    if (instance.IDEfectoEspecial != prefab.IDEfectoEspecial)
    {
      return int.MinValue;
    }

    string normalizedPrefabName = NormalizeItemName(prefab.sNombreItem);
    bool nameMatches = !string.IsNullOrEmpty(normalizedInstanceName)
      && normalizedInstanceName == normalizedPrefabName;
    bool spriteMatches = instance.imItem != null && instance.imItem == prefab.imItem;
    bool priceMatches = instance.iPrecio == prefab.iPrecio;

    if (!nameMatches && !(spriteMatches && priceMatches))
    {
      return int.MinValue;
    }

    int score = 0;
    if (nameMatches)
    {
      score += 100;
    }

    if (priceMatches)
    {
      score += 20;
    }

    if (spriteMatches)
    {
      score += 10;
    }

    if (instance.GetType() == prefab.GetType())
    {
      score += 5;
    }

    return score;
  }

  private static bool IsSameItemCategory(Item instance, Item prefab)
  {
    if (instance == null || prefab == null)
    {
      return false;
    }

    if (instance is Arma)
    {
      return prefab is Arma;
    }

    if (instance is Armadura)
    {
      return prefab is Armadura;
    }

    if (instance is Accesorio)
    {
      return prefab is Accesorio;
    }

    if (instance is Consumible)
    {
      return prefab is Consumible;
    }

    return instance.GetType() == prefab.GetType();
  }

  private static string NormalizeItemName(string value)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return string.Empty;
    }

    string normalized = value.Trim().Normalize(NormalizationForm.FormD);
    StringBuilder builder = new StringBuilder(normalized.Length);

    for (int i = 0; i < normalized.Length; i++)
    {
      char current = normalized[i];
      UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(current);
      if (category == UnicodeCategory.NonSpacingMark)
      {
        continue;
      }

      if (char.IsLetterOrDigit(current))
      {
        builder.Append(char.ToLowerInvariant(current));
      }
    }

    return builder.ToString();
  }
}
