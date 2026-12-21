using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class SaveGameService
{
  private const string DefaultFileName = "campaign_save.json";
  private const string TempFileSuffix = ".tmp";
  private const string BackupFileSuffix = ".bak";
  private const string RecoveryFileSuffix = ".recovery";
  private const string CorruptFileSuffix = ".corrupt";

  [Serializable]
  private sealed class CabeceraGuardado
  {
    public int version = 0;
  }

  private static SaveFileData pendingLoadData;
  private static string pendingLoadFailureMessage;

#if UNITY_EDITOR
  public static string DirectorioEnsayo { get; set; }
#endif
  internal static string DirectorioPartidas
  {
    get
    {
#if UNITY_EDITOR
      if (Application.isPlaying && !string.IsNullOrEmpty(DirectorioEnsayo)) return DirectorioEnsayo;
#endif
      return Application.persistentDataPath;
    }
  }

  public static string GetDefaultSavePath()
  {
    return Path.Combine(DirectorioPartidas, DefaultFileName);
  }

  public static bool HasPendingLoad()
  {
    return pendingLoadData != null;
  }

  public static void QueuePendingLoad(SaveFileData saveFileData)
  {
    pendingLoadData = saveFileData;
  }

  public static void ClearPendingLoad()
  {
    pendingLoadData = null;
  }

  public static void ReportPendingLoadFailure(string message)
  {
    pendingLoadFailureMessage = message;
  }

  public static bool TryConsumePendingLoadFailure(out string message)
  {
    message = pendingLoadFailureMessage;
    pendingLoadFailureMessage = null;
    return !string.IsNullOrWhiteSpace(message);
  }

  public static bool TryConsumePendingLoad(out SaveFileData saveFileData)
  {
    saveFileData = pendingLoadData;
    pendingLoadData = null;
    return saveFileData != null;
  }

  public static bool HasSaveFile(string path = null)
  {
    return TryReadSaveFile(out _, out _, path);
  }

  public static bool TryWriteSaveFile(SaveFileData saveFileData, out string error, string path = null)
  {
    error = string.Empty;
    if (EstudioBatalla.ModoEstudio.Activo) { error = "Modo Estudio: no se guarda."; return false; } // Estudio de Batalla
    if (saveFileData == null)
    {
      error = "SaveFileData nulo.";
      return false;
    }

    string tempPath = string.Empty;
    try
    {
      string resolvedPath = ResolvePath(path);
      // F5 and autosave do not prompt. Never overwrite a save made by a newer build.
      if (File.Exists(resolvedPath)
        && !TryReadSaveFileAtPath(resolvedPath, out _, out string existingError, out bool fromNewerVersion)
        && fromNewerVersion)
      {
        error = existingError;
        return false;
      }

      saveFileData.MarcarGuardadoAhora();
      tempPath = GetTempPath(resolvedPath);
      string directory = Path.GetDirectoryName(resolvedPath);
      if (!string.IsNullOrWhiteSpace(directory))
      {
        Directory.CreateDirectory(directory);
      }

      string json = JsonUtility.ToJson(saveFileData, true);
      if (!IsStructurallyValidJson(json))
      {
        error = "El estado serializado de la campaña no es valido. Se conserva el guardado anterior.";
        return false;
      }

      WriteAllTextDurable(tempPath, json);

      // Verifica el temporal antes de confirmarlo: si quedo truncado o no se puede deserializar,
      // el guardado anterior (principal + copia) queda intacto.
      if (!TryReadSaveFileAtPath(tempPath, out _, out string verifyError))
      {
        error = "La verificacion del guardado fallo (" + verifyError + "). Se conserva el guardado anterior.";
        return false;
      }

      CommitTempFile(tempPath, resolvedPath);
      return true;
    }
    catch (Exception ex)
    {
      error = ex.Message;
      return false;
    }
    finally
    {
      TryDeleteTemporaryFile(tempPath);
    }
  }

  public static bool TryReadSaveFile(out SaveFileData saveFileData, out string error, string path = null)
  {
    return TryReadSaveFile(out saveFileData, out error, out _, path);
  }

  public static bool TryReadSaveFile(out SaveFileData saveFileData, out string error, out bool incompatiblePorVersion, string path = null)
  {
    saveFileData = null;
    error = string.Empty;
    incompatiblePorVersion = false;

    string resolvedPath = ResolvePath(path);
    if (TryReadSaveFileAtPath(resolvedPath, out saveFileData, out string primaryError, out bool primaryFromNewerVersion))
    {
      return true;
    }

    // An intact newer save must not be replaced by an older backup.
    if (primaryFromNewerVersion)
    {
      incompatiblePorVersion = true;
      error = primaryError;
      return false;
    }

    string backupPath = GetBackupPath(resolvedPath);
    if (TryReadSaveFileAtPath(backupPath, out saveFileData, out string backupError))
    {
      RestorePrimaryFromRecoveryFile(backupPath, resolvedPath);
      Debug.LogWarning("[SaveGame] El guardado principal no era valido. Se recupero la copia de seguridad.");
      return true;
    }

    string tempPath = GetTempPath(resolvedPath);
    if (TryReadSaveFileAtPath(tempPath, out saveFileData, out string tempError))
    {
      if (RestorePrimaryFromRecoveryFile(tempPath, resolvedPath))
      {
        TryDeleteTemporaryFile(tempPath);
      }
      Debug.LogWarning("[SaveGame] Se recupero un guardado temporal que habia quedado sin confirmar.");
      return true;
    }

    error = primaryError;
    if (File.Exists(backupPath))
    {
      error += " Copia de seguridad: " + backupError;
    }
    if (File.Exists(tempPath))
    {
      error += " Archivo temporal: " + tempError;
    }
    return false;
  }

  public static bool TryQueuePendingLoadFromFile(out string error, string path = null)
  {
    error = string.Empty;
    if (!TryReadSaveFile(out SaveFileData saveFileData, out error, path))
    {
      return false;
    }

    QueuePendingLoad(saveFileData);
    return true;
  }

  public static bool DeleteSaveFile(out string error, string path = null)
  {
    error = string.Empty;

    try
    {
      string resolvedPath = ResolvePath(path);
      string[] paths =
      {
        resolvedPath,
        GetTempPath(resolvedPath),
        GetBackupPath(resolvedPath),
        GetRecoveryPath(resolvedPath),
        GetCorruptPath(resolvedPath)
      };

      foreach (string filePath in paths)
      {
        DeleteFileIfExists(filePath);
      }
      return true;
    }
    catch (Exception ex)
    {
      error = ex.Message;
      return false;
    }
  }

  private static string ResolvePath(string path)
  {
    return string.IsNullOrWhiteSpace(path) ? GetDefaultSavePath() : path;
  }

  private static string GetTempPath(string resolvedPath)
  {
    return resolvedPath + TempFileSuffix;
  }

  private static string GetBackupPath(string resolvedPath)
  {
    return resolvedPath + BackupFileSuffix;
  }

  private static string GetRecoveryPath(string resolvedPath)
  {
    return resolvedPath + RecoveryFileSuffix;
  }

  private static string GetCorruptPath(string resolvedPath)
  {
    return resolvedPath + CorruptFileSuffix;
  }

  // True si existe cualquiera de los archivos del guardado (principal, copia o temporal),
  // aunque ninguno sea valido. Permite distinguir "slot vacio" de "slot danado".
  public static bool AnySaveArtifactExists(string path = null)
  {
    string resolvedPath = ResolvePath(path);
    return File.Exists(resolvedPath) || File.Exists(GetBackupPath(resolvedPath)) || File.Exists(GetTempPath(resolvedPath));
  }

  public static bool TryGetLastWriteTimeUtc(out DateTime lastWriteUtc, out long length, string path = null)
  {
    lastWriteUtc = DateTime.MinValue;
    length = 0;
    try
    {
      string resolvedPath = ResolvePath(path);
      foreach (string candidate in new[] { resolvedPath, GetBackupPath(resolvedPath), GetTempPath(resolvedPath) })
      {
        if (!File.Exists(candidate)) { continue; }
        FileInfo info = new FileInfo(candidate);
        DateTime fecha = info.LastWriteTimeUtc;
        if (fecha > lastWriteUtc) { lastWriteUtc = fecha; }
        length += info.Length;
      }
      return lastWriteUtc != DateTime.MinValue;
    }
    catch (Exception)
    {
      return false;
    }
  }

  private static void CommitTempFile(string tempPath, string resolvedPath)
  {
    string backupPath = GetBackupPath(resolvedPath);
    if (!File.Exists(resolvedPath))
    {
      File.Copy(tempPath, backupPath, true);
      File.Move(tempPath, resolvedPath);
      return;
    }

    try
    {
      File.Replace(tempPath, resolvedPath, backupPath, true);
    }
    catch (PlatformNotSupportedException)
    {
      CommitTempFileFallback(tempPath, resolvedPath, backupPath);
    }
    catch (NotSupportedException)
    {
      CommitTempFileFallback(tempPath, resolvedPath, backupPath);
    }
  }

  private static void CommitTempFileFallback(string tempPath, string resolvedPath, string backupPath)
  {
    File.Copy(resolvedPath, backupPath, true);
    File.Copy(tempPath, resolvedPath, true);
  }

  private static bool TryReadSaveFileAtPath(string filePath, out SaveFileData saveFileData, out string error)
  {
    return TryReadSaveFileAtPath(filePath, out saveFileData, out error, out _);
  }

  private static bool TryReadSaveFileAtPath(string filePath, out SaveFileData saveFileData, out string error, out bool fromNewerVersion)
  {
    saveFileData = null;
    error = string.Empty;
    fromNewerVersion = false;

    try
    {
      if (!File.Exists(filePath))
      {
        error = "No existe el archivo de guardado.";
        return false;
      }

      string json = File.ReadAllText(filePath);
      if (string.IsNullOrWhiteSpace(json))
      {
        error = "El archivo de guardado esta vacio.";
        return false;
      }
      if (!IsStructurallyValidJson(json))
      {
        error = "El archivo de guardado esta truncado o danado.";
        return false;
      }
      // New versions may change the names or types of all other blocks.
      var cabecera = JsonUtility.FromJson<CabeceraGuardado>(json);
      if (cabecera != null && cabecera.version > SaveFileData.CurrentVersion)
      {
        fromNewerVersion = true;
        error = "El archivo de guardado pertenece a una version posterior incompatible.";
        return false;
      }

      if (!HasRequiredSaveStructure(json))
      {
        error = "El archivo de guardado no contiene todos los bloques requeridos.";
        return false;
      }

      saveFileData = JsonUtility.FromJson<SaveFileData>(json);
      if (saveFileData == null)
      {
        error = "No se pudo deserializar el archivo de guardado.";
        return false;
      }
      if (saveFileData.version < SaveFileData.MinimumCompatibleVersion)
      {
        error = "Esta partida usa un formato anterior a v26 y no puede cargarse. Inicia una campaña nueva.";
        saveFileData = null;
        return false;
      }
      Normalizar(saveFileData);
      return true;
    }
    catch (Exception ex)
    {
      error = ex.Message;
      saveFileData = null;
      return false;
    }
  }

  // Detecta el fallo mas comun (archivo cortado a mitad de escritura): el JSON debe empezar con '{',
  // terminar con '}' y tener llaves/corchetes balanceados fuera de las cadenas de texto.
  private static bool IsStructurallyValidJson(string json)
  {
    if (string.IsNullOrWhiteSpace(json))
    {
      return false;
    }

    int start = 0;
    int end = json.Length - 1;
    while (start <= end && char.IsWhiteSpace(json[start])) { start++; }
    while (end >= start && char.IsWhiteSpace(json[end])) { end--; }
    if (start >= end || json[start] != '{' || json[end] != '}')
    {
      return false;
    }

    int depth = 0;
    bool inString = false;
    for (int i = start; i <= end; i++)
    {
      char c = json[i];
      if (inString)
      {
        if (c == '\\') { i++; }
        else if (c == '"') { inString = false; }
        continue;
      }

      if (c == '"') { inString = true; }
      else if (c == '{' || c == '[') { depth++; }
      else if (c == '}' || c == ']')
      {
        depth--;
        if (depth < 0) { return false; }
        if (depth == 0 && i != end) { return false; }
      }
    }

    return depth == 0 && !inString;
  }

  private static void WriteAllTextDurable(string path, string contents)
  {
    byte[] bytes = new UTF8Encoding(false).GetBytes(contents);
    using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
    {
      stream.Write(bytes, 0, bytes.Length);
      stream.Flush(true);
    }
  }

  private static bool HasRequiredSaveStructure(string json)
  {
    return json.IndexOf("\"version\"", StringComparison.Ordinal) >= 0
      && json.IndexOf("\"campaign\"", StringComparison.Ordinal) >= 0
      && json.IndexOf("\"map\"", StringComparison.Ordinal) >= 0
      && json.IndexOf("\"party\"", StringComparison.Ordinal) >= 0
      && json.IndexOf("\"sequitos\"", StringComparison.Ordinal) >= 0;
  }

  private static bool RestorePrimaryFromRecoveryFile(string recoverySourcePath, string resolvedPath)
  {
    string recoveryPath = GetRecoveryPath(resolvedPath);
    try
    {
      if (File.Exists(resolvedPath))
      {
        // Conserva el archivo danado para diagnostico antes de reemplazarlo.
        File.Copy(resolvedPath, GetCorruptPath(resolvedPath), true);
      }
      File.Copy(recoverySourcePath, recoveryPath, true);
      if (File.Exists(resolvedPath))
      {
        File.Replace(recoveryPath, resolvedPath, null, true);
      }
      else
      {
        File.Move(recoveryPath, resolvedPath);
      }
      return true;
    }
    catch (Exception ex)
    {
      Debug.LogWarning("[SaveGame] Se pudo leer el respaldo, pero no se pudo restaurar el archivo principal. " + ex.Message);
      return false;
    }
    finally
    {
      TryDeleteTemporaryFile(recoveryPath);
    }
  }

  private static void DeleteFileIfExists(string filePath)
  {
    if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
    {
      File.Delete(filePath);
    }
  }

  private static void TryDeleteTemporaryFile(string filePath)
  {
    try
    {
      DeleteFileIfExists(filePath);
    }
    catch (Exception ex)
    {
      Debug.LogWarning("[SaveGame] No se pudo limpiar un archivo temporal. " + ex.Message);
    }
  }

  private static void Normalizar(SaveFileData saveFileData)
  {
    if (saveFileData.campaign == null)
    {
      saveFileData.campaign = new CampaignSaveData();
    }
    if (saveFileData.campaign.estadosCaravana == null)
    {
      saveFileData.campaign.estadosCaravana = new EstadosCaravanaSaveData();
    }
    if (saveFileData.campaign.tutorialTooltipsVistos == null)
    {
      saveFileData.campaign.tutorialTooltipsVistos = new List<string>();
    }
    if (saveFileData.campaign.zonasEstado == null)
    {
      saveFileData.campaign.zonasEstado = new List<int>();
    }
    if (saveFileData.campaign.nodoActual == null)
    {
      saveFileData.campaign.nodoActual = new NodeReferenceSaveData();
    }
    if (saveFileData.campaign.nodoDestinoActual == null)
    {
      saveFileData.campaign.nodoDestinoActual = new NodeReferenceSaveData();
    }
    if (saveFileData.campaign.eventosAleatoriosUsadosMapa == null)
    {
      saveFileData.campaign.eventosAleatoriosUsadosMapa = new List<int>();
    }
    if (saveFileData.campaign.bitacora == null)
    {
      saveFileData.campaign.bitacora = new BitacoraSaveData();
    }
    if (saveFileData.campaign.ultimasAparienciasPorClase == null)
    {
      saveFileData.campaign.ultimasAparienciasPorClase = new List<UltimaAparienciaClaseSaveData>();
    }
    NormalizarBitacora(saveFileData.campaign.bitacora);
    saveFileData.AsegurarDisplayName();

    if (saveFileData.map == null)
    {
      saveFileData.map = new MapSaveData();
    }
    if (saveFileData.map.nodes == null)
    {
      saveFileData.map.nodes = new List<NodeSaveData>();
    }
    if (saveFileData.map.settlementsForzados == null)
    {
      saveFileData.map.settlementsForzados = new List<NodeReferenceSaveData>();
    }
    foreach (NodeSaveData node in saveFileData.map.nodes)
    {
      if (node != null && node.conexiones == null)
      {
        node.conexiones = new List<CaminoConexionSaveData>();
      }
    }

    if (saveFileData.party == null)
    {
      saveFileData.party = new PartySaveData();
    }
    if (saveFileData.party.characters == null)
    {
      saveFileData.party.characters = new List<CharacterSaveData>();
    }
    if (saveFileData.party.inventoryItemIds == null)
    {
      saveFileData.party.inventoryItemIds = new List<string>();
    }
    if (saveFileData.party.selectedBattleCharacterIds == null)
    {
      saveFileData.party.selectedBattleCharacterIds = new List<string>();
    }
    foreach (CharacterSaveData character in saveFileData.party.characters)
    {
      NormalizarPersonaje(character);
    }

    if (saveFileData.sequitos == null)
    {
      saveFileData.sequitos = new SequitosSaveData();
    }
    if (saveFileData.sequitos.sequitosActivos == null)
    {
      saveFileData.sequitos.sequitosActivos = new List<int>();
    }
    if (saveFileData.sequitos.mercaderesItemsVendidosIds == null)
    {
      saveFileData.sequitos.mercaderesItemsVendidosIds = new List<string>();
    }
    if (saveFileData.sequitos.herreriaStockIds == null)
    {
      saveFileData.sequitos.herreriaStockIds = new List<string>();
    }

    if (saveFileData.metaprogresion == null)
    {
      saveFileData.metaprogresion = new MetaprogresionSaveData();
    }
    if (saveFileData.metaprogresion.presagiosRegionesPendientes == null)
    {
      saveFileData.metaprogresion.presagiosRegionesPendientes = new List<PresagioRegionPendienteSaveData>();
    }
    if (saveFileData.metaprogresion.zonasVisitadas == null)
    {
      saveFileData.metaprogresion.zonasVisitadas = new List<int>();
    }
    if (saveFileData.metaprogresion.climasExclusivosDescubiertos == null)
    {
      saveFileData.metaprogresion.climasExclusivosDescubiertos = new List<int>();
    }
  }

  private static void NormalizarBitacora(BitacoraSaveData bitacora)
  {
    if (bitacora == null)
    {
      return;
    }

    if (bitacora.entradasCampania == null)
    {
      bitacora.entradasCampania = new List<BitacoraEntradaSaveData>();
    }
    if (bitacora.dias == null)
    {
      bitacora.dias = new List<BitacoraDiaSaveData>();
    }

    foreach (BitacoraDiaSaveData dia in bitacora.dias)
    {
      if (dia != null && dia.entradas == null)
      {
        dia.entradas = new List<BitacoraEntradaSaveData>();
      }
    }
  }

  private static void NormalizarPersonaje(CharacterSaveData character)
  {
    if (character == null)
    {
      return;
    }

    if (character.habilidades == null)
    {
      character.habilidades = Array.Empty<int>();
    }
    if (character.actividades == null)
    {
      character.actividades = Array.Empty<int>();
    }
    if (character.rasgos == null)
    {
      character.rasgos = Array.Empty<int>();
    }
    if (character.equipment == null)
    {
      character.equipment = new EquipmentSaveData();
    }
  }
}
