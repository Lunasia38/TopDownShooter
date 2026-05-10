using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int version = 1;
    public PlayerSaveData playerData;
    public GameProgressSaveData gameProgress;
    public BackpackSaveData backpackData;
}

[Serializable]
public class PlayerSaveData
{
    public int maxHealth;
    public int currentHealth;
    public float moveSpeed;
    public float damageMultiplier;
    public int normalStorageCapacity;
    public int safeBoxCapacity;
    public int warehouseCapacity;
    public int activeEquipmentIndex;
}

[Serializable]
public class GameProgressSaveData
{
    public int highestUnlockedLevel;
    public List<string> levelCompleted;
    public int totalKills;
    public bool wasInLevel;
}

[Serializable]
public class BackpackSaveData
{
    public List<InventorySlotData> equipmentSlots;
    public List<InventorySlotData> normalStorageSlots;
    public List<InventorySlotData> safeBoxSlots;
    public List<InventorySlotData> warehouseSlots;
    public List<QuickBarSlotData> quickBarSlots;
}
