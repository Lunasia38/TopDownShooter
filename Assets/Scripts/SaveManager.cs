using System;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    public PlayerDataSO playerData;
    public GameProgressSO gameProgress;

    private float _autoSaveInterval = 300f;
    private float _autoSaveTimer;

    public event Action OnSave;
    public event Action OnLoad;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        LoadGame();
    }

    private void Update()
    {
        _autoSaveTimer += Time.unscaledDeltaTime;
        if (_autoSaveTimer >= _autoSaveInterval)
        {
            _autoSaveTimer = 0f;
            SaveGame();
            Debug.Log("[SaveManager] Auto-save triggered");
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveGame();
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    public void SaveGame()
    {
        InventoryManager inventoryMgr = InventoryManager.Instance;
        if (inventoryMgr == null)
            return;

        SaveSystem.Save(playerData, gameProgress, inventoryMgr);
        OnSave?.Invoke();
    }

    public void LoadGame()
    {
        InventoryManager inventoryMgr = InventoryManager.Instance;
        if (inventoryMgr == null)
            return;

        SaveData saveData = SaveSystem.Load();
        if (saveData == null)
        {
            Debug.Log("[SaveManager] No save data, starting fresh");
            return;
        }

        if (saveData.gameProgress != null && saveData.gameProgress.wasInLevel)
        {
            Debug.Log("[SaveManager] Crash recovery: treating as extract failed");
            HandleCrashRecovery(saveData);
        }

        SaveSystem.ApplySaveData(saveData, playerData, gameProgress, inventoryMgr);
        OnLoad?.Invoke();
    }

    public void MarkEnterLevel()
    {
        if (gameProgress == null)
            return;

        gameProgress.wasInLevel = true;
        SaveGame();
    }

    public void MarkExitLevel()
    {
        if (gameProgress == null)
            return;

        gameProgress.wasInLevel = false;
        SaveGame();
    }

    private void HandleCrashRecovery(SaveData saveData)
    {
        if (saveData.backpackData != null)
        {
            ClearSlots(saveData.backpackData.equipmentSlots);
            ClearSlots(saveData.backpackData.normalStorageSlots);
        }

        if (saveData.gameProgress != null)
            saveData.gameProgress.wasInLevel = false;
    }

    private void ClearSlots(System.Collections.Generic.List<InventorySlotData> slots)
    {
        if (slots == null)
            return;

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null)
                slots[i] = new InventorySlotData();
            else
            {
                slots[i].itemID = string.Empty;
                slots[i].count = 0;
                slots[i].remainingShots = -1;
                slots[i].isOverflow = false;
            }
        }
    }
}
