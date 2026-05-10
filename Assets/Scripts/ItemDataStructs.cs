using System;

[Serializable]
public class WeaponData
{
    public WeaponType weaponType;
    public int damage;
    public float fireRate;
    public float range;
    public int maxShots;
    public float spreadAngle;
}

[Serializable]
public class UsableItemData
{
    public EffectType effectType;
    public int effectValue;
    public float useTime = 3f;
    public float slowDuringUse = 1f;
}

[Serializable]
public class QuickBarSlotData
{
    public string boundItemID = string.Empty;
    public int slotIndex;
}
