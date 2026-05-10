using System.IO;
using UnityEngine;

public static class SaveSystem
{
    private static readonly string SavePath = Path.Combine(Application.persistentDataPath, "save.json");
    private const int CurrentVersion = 1;

    public static void Save(PlayerDataSO playerSO, GameProgressSO progressSO, InventoryManager inventoryMgr)
    {
        if (playerSO == null || progressSO == null || inventoryMgr == null)
            return;

        SaveData saveData = new SaveData
        {
            version = CurrentVersion,
            playerData = playerSO.ToSaveData(),
            gameProgress = progressSO.ToSaveData(),
            backpackData = inventoryMgr.ToSaveData()
        };

        string json = JsonUtility.ToJson(saveData, true);
        SafeWrite(SavePath, json);
        Debug.Log($"[SaveSystem] Saved to {SavePath}");
    }

    public static SaveData Load()
    {
        if (!File.Exists(SavePath))
        {
            Debug.Log("[SaveSystem] No save file found");
            return null;
        }

        string json = File.ReadAllText(SavePath);
        SaveData saveData = JsonUtility.FromJson<SaveData>(json);
        if (saveData == null)
        {
            Debug.LogWarning("[SaveSystem] Failed to parse save file");
            return null;
        }

        if (saveData.version != CurrentVersion && !MigrateSave(saveData))
        {
            Debug.LogWarning("[SaveSystem] Migration failed, resetting save");
            DeleteSave();
            return null;
        }

        Debug.Log("[SaveSystem] Loaded save data");
        return saveData;
    }

    public static void ApplySaveData(SaveData saveData, PlayerDataSO playerSO, GameProgressSO progressSO, InventoryManager inventoryMgr)
    {
        if (saveData == null)
            return;

        playerSO?.FromSaveData(saveData.playerData);
        progressSO?.FromSaveData(saveData.gameProgress);
        inventoryMgr?.LoadFromSaveData(saveData.backpackData);
    }

    public static void DeleteSave()
    {
        if (File.Exists(SavePath))
            File.Delete(SavePath);

        Debug.Log("[SaveSystem] Save file deleted");
    }

    public static bool SaveExists()
    {
        return File.Exists(SavePath);
    }

    private static void SafeWrite(string path, string content)
    {
        string tempPath = path + ".tmp";
        string backupPath = path + ".bak";

        File.WriteAllText(tempPath, content);

        if (File.Exists(path))
            File.Copy(path, backupPath, true);

        File.Copy(tempPath, path, true);
        File.Delete(tempPath);
    }

    private static bool MigrateSave(SaveData saveData)
    {
        return false;
    }
}
