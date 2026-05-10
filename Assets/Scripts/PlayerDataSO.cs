using UnityEngine;

[CreateAssetMenu(fileName = "PlayerDataSO", menuName = "Game/PlayerDataSO")]
public class PlayerDataSO : ScriptableObject
{
    public int maxHealth = 100;
    public int currentHealth = 100;
    public float moveSpeed = 6f;
    public float damageMultiplier = 1f;
    public int normalStorageCapacity = 15;
    public int safeBoxCapacity = 4;
    public int warehouseCapacity = 100;
    public int activeEquipmentIndex;

    public PlayerSaveData ToSaveData()
    {
        return new PlayerSaveData
        {
            maxHealth = maxHealth,
            currentHealth = currentHealth,
            moveSpeed = moveSpeed,
            damageMultiplier = damageMultiplier,
            normalStorageCapacity = normalStorageCapacity,
            safeBoxCapacity = safeBoxCapacity,
            warehouseCapacity = warehouseCapacity,
            activeEquipmentIndex = activeEquipmentIndex
        };
    }

    public void FromSaveData(PlayerSaveData data)
    {
        if (data == null)
            return;

        maxHealth = data.maxHealth;
        currentHealth = data.currentHealth;
        moveSpeed = data.moveSpeed;
        damageMultiplier = data.damageMultiplier;
        normalStorageCapacity = data.normalStorageCapacity;
        safeBoxCapacity = data.safeBoxCapacity;
        warehouseCapacity = data.warehouseCapacity;
        activeEquipmentIndex = data.activeEquipmentIndex;
    }
}
