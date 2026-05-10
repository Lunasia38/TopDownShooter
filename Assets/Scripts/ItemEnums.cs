using System;

[Flags]
public enum SlotType
{
    None = 0,
    Equipment = 1,
    NormalStorage = 2,
    SafeBox = 4,
    Warehouse = 8,
    QuickBar = 16,
    AllExceptEquipment = NormalStorage | SafeBox | Warehouse | QuickBar,
    All = Equipment | NormalStorage | SafeBox | Warehouse | QuickBar
}

public enum ItemType
{
    Weapon,
    Currency,
    UsableItem,
    MaterialItem
}

public enum WeaponType
{
    Pistol,
    Shotgun,
    Rifle,
    Laser,
    RocketLauncher,
    Fist
}

public enum EffectType
{
    Heal,
    ThrowDamage,
    BuffSpeed
}

public enum InventoryGridType
{
    Equipment,
    NormalStorage,
    SafeBox,
    Warehouse
}
