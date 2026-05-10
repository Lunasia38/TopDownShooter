using UnityEngine;

[CreateAssetMenu(fileName = "ItemDefinition", menuName = "Game/ItemDefinition")]
public class ItemDefinition : ScriptableObject
{
    public string itemID;
    public string itemName;
    [TextArea]
    public string description;
    public Sprite icon;
    public ItemType itemType;
    public int maxStack = 1;
    public SlotType allowedSlotTypes = SlotType.AllExceptEquipment;
    public WeaponData weaponData;
    public UsableItemData usableItemData;
}
