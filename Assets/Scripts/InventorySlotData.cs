using System;

[Serializable]
public class InventorySlotData
{
    public string itemID = string.Empty;
    public int count;
    public int remainingShots = -1;
    public bool isOverflow;

    public bool IsEmpty()
    {
        return string.IsNullOrEmpty(itemID) || count <= 0;
    }

    public InventorySlotData Clone()
    {
        return new InventorySlotData
        {
            itemID = itemID,
            count = count,
            remainingShots = remainingShots,
            isOverflow = isOverflow
        };
    }
}
