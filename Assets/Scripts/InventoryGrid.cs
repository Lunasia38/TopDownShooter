using System;
using System.Collections.Generic;

public class InventoryGrid
{
    public InventoryGridType GridType { get; }
    public int Capacity { get; private set; }
    public int SlotCount => _slots.Count;

    public event Action<int> SlotChanged;
    public event Action GridResized;

    private readonly List<InventorySlotData> _slots = new List<InventorySlotData>();
    private readonly ItemDatabaseSO _database;

    public InventoryGrid(InventoryGridType gridType, int initialCapacity, ItemDatabaseSO database)
    {
        GridType = gridType;
        Capacity = Math.Max(0, initialCapacity);
        _database = database;

        for (int i = 0; i < Capacity; i++)
            _slots.Add(CreateEmptySlot(false));
    }

    public InventorySlotData GetSlot(int index)
    {
        if (!IsValidIndex(index))
            return null;

        return _slots[index];
    }

    public void SetSlot(int index, InventorySlotData data)
    {
        if (!IsValidIndex(index))
            return;

        bool isOverflow = index >= Capacity || (data != null && data.isOverflow);
        _slots[index] = SanitizeSlot(data, isOverflow);
        SlotChanged?.Invoke(index);
    }

    public bool CanPlaceItem(string itemID, int targetSlotIndex)
    {
        if (!IsActiveIndex(targetSlotIndex))
            return false;

        ItemDefinition definition = _database != null ? _database.GetItem(itemID) : null;
        if (definition == null)
            return false;

        if (!AllowsSlotType(definition.allowedSlotTypes))
            return false;

        InventorySlotData targetSlot = _slots[targetSlotIndex];
        if (targetSlot.IsEmpty())
            return true;

        return targetSlot.itemID == itemID && targetSlot.count < GetMaxStack(definition);
    }

    public bool AddItem(string itemID, int amount, out int remainder)
    {
        remainder = Math.Max(0, amount);
        if (remainder <= 0)
            return true;

        ItemDefinition definition = _database != null ? _database.GetItem(itemID) : null;
        if (definition == null || !AllowsSlotType(definition.allowedSlotTypes))
            return false;

        int maxStack = GetMaxStack(definition);
        bool changed = false;

        if (maxStack > 1)
        {
            for (int i = 0; i < Capacity && remainder > 0; i++)
            {
                InventorySlotData slot = _slots[i];
                if (slot.IsEmpty() || slot.itemID != itemID || slot.count >= maxStack)
                    continue;

                int addCount = Math.Min(remainder, maxStack - slot.count);
                slot.count += addCount;
                remainder -= addCount;
                changed = true;
                SlotChanged?.Invoke(i);
            }
        }

        while (remainder > 0)
        {
            int emptyIndex = FindFirstEmptySlot();
            if (emptyIndex < 0)
                break;

            int addCount = Math.Min(remainder, maxStack);
            _slots[emptyIndex] = CreateFilledSlot(definition, addCount, false);
            remainder -= addCount;
            changed = true;
            SlotChanged?.Invoke(emptyIndex);
        }

        return changed && remainder == 0;
    }

    public bool RemoveItem(string itemID, int amount)
    {
        if (string.IsNullOrEmpty(itemID) || amount <= 0)
            return false;

        if (GetItemCount(itemID) < amount)
            return false;

        int remaining = amount;
        for (int i = SlotCount - 1; i >= 0 && remaining > 0; i--)
        {
            InventorySlotData slot = _slots[i];
            if (slot.IsEmpty() || slot.itemID != itemID)
                continue;

            int removeCount = Math.Min(remaining, slot.count);
            slot.count -= removeCount;
            remaining -= removeCount;

            if (slot.count <= 0)
                _slots[i] = CreateEmptySlot(i >= Capacity);

            SlotChanged?.Invoke(i);
        }

        return remaining == 0;
    }

    public int GetItemCount(string itemID)
    {
        int total = 0;
        for (int i = 0; i < SlotCount; i++)
        {
            InventorySlotData slot = _slots[i];
            if (!slot.IsEmpty() && slot.itemID == itemID)
                total += slot.count;
        }

        return total;
    }

    public bool HasItem(string itemID, int amount)
    {
        return GetItemCount(itemID) >= amount;
    }

    public bool IsFull()
    {
        return FindFirstEmptySlot() < 0;
    }

    public int FindFirstEmptySlot()
    {
        for (int i = 0; i < Capacity; i++)
        {
            if (_slots[i].IsEmpty())
                return i;
        }

        return -1;
    }

    public int FindSlotWithItem(string itemID)
    {
        for (int i = 0; i < Capacity; i++)
        {
            InventorySlotData slot = _slots[i];
            if (!slot.IsEmpty() && slot.itemID == itemID)
                return i;
        }

        return -1;
    }

    public int FindStackableSlot(string itemID, int maxStack)
    {
        for (int i = 0; i < Capacity; i++)
        {
            InventorySlotData slot = _slots[i];
            if (!slot.IsEmpty() && slot.itemID == itemID && slot.count < maxStack)
                return i;
        }

        return -1;
    }

    public void MoveSlot(int fromIndex, int toIndex, InventoryGrid targetGrid)
    {
        if (!IsValidIndex(fromIndex) || targetGrid == null)
            return;

        InventorySlotData sourceSlot = _slots[fromIndex];
        if (sourceSlot == null || sourceSlot.IsEmpty())
            return;

        if (!targetGrid.CanPlaceItem(sourceSlot.itemID, toIndex))
            return;

        InventorySlotData targetSlot = targetGrid.GetSlot(toIndex);
        if (targetSlot == null)
            return;

        if (targetSlot.IsEmpty())
        {
            targetGrid.SetSlot(toIndex, sourceSlot.Clone());
            SetSlot(fromIndex, CreateEmptySlot(fromIndex >= Capacity));
            return;
        }

        ItemDefinition definition = _database != null ? _database.GetItem(sourceSlot.itemID) : null;
        if (definition == null || targetSlot.itemID != sourceSlot.itemID)
            return;

        int maxStack = GetMaxStack(definition);
        int addCount = Math.Min(sourceSlot.count, maxStack - targetSlot.count);
        if (addCount <= 0)
            return;

        InventorySlotData mergedTarget = targetSlot.Clone();
        mergedTarget.count += addCount;
        targetGrid.SetSlot(toIndex, mergedTarget);

        InventorySlotData remainingSource = sourceSlot.Clone();
        remainingSource.count -= addCount;
        if (remainingSource.count <= 0)
            remainingSource = CreateEmptySlot(fromIndex >= Capacity);

        SetSlot(fromIndex, remainingSource);
    }

    public void SwapSlots(int indexA, InventoryGrid gridB, int indexB)
    {
        if (!IsValidIndex(indexA) || gridB == null)
            return;

        InventorySlotData slotA = _slots[indexA];
        InventorySlotData slotB = gridB.GetSlot(indexB);
        if (slotB == null)
            return;

        bool aCanMove = slotA == null || slotA.IsEmpty() || gridB.CanPlaceItem(slotA.itemID, indexB);
        bool bCanMove = slotB.IsEmpty() || CanPlaceItem(slotB.itemID, indexA);

        if (!aCanMove || !bCanMove)
            return;

        SetSlot(indexA, slotB.Clone());
        gridB.SetSlot(indexB, slotA != null ? slotA.Clone() : CreateEmptySlot(indexB >= gridB.Capacity));
    }

    public void Resize(int newCapacity)
    {
        newCapacity = Math.Max(0, newCapacity);
        if (newCapacity == Capacity)
            return;

        if (newCapacity > Capacity)
        {
            while (_slots.Count < newCapacity)
                _slots.Add(CreateEmptySlot(false));

            for (int i = 0; i < newCapacity && i < _slots.Count; i++)
                _slots[i].isOverflow = false;
        }
        else
        {
            while (_slots.Count < Capacity)
                _slots.Add(CreateEmptySlot(false));

            for (int i = newCapacity; i < _slots.Count; i++)
                _slots[i].isOverflow = true;
        }

        Capacity = newCapacity;
        GridResized?.Invoke();
    }

    public List<InventorySlotData> GetAllSlots()
    {
        List<InventorySlotData> result = new List<InventorySlotData>(_slots.Count);
        for (int i = 0; i < _slots.Count; i++)
            result.Add(_slots[i].Clone());

        return result;
    }

    public void LoadFromSlotData(List<InventorySlotData> data)
    {
        _slots.Clear();

        if (data != null)
        {
            for (int i = 0; i < data.Count; i++)
            {
                bool isOverflow = i >= Capacity;
                _slots.Add(SanitizeSlot(data[i], isOverflow));
            }
        }

        while (_slots.Count < Capacity)
            _slots.Add(CreateEmptySlot(false));

        GridResized?.Invoke();

        for (int i = 0; i < _slots.Count; i++)
            SlotChanged?.Invoke(i);
    }

    public void Clear()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i] = CreateEmptySlot(i >= Capacity);
            SlotChanged?.Invoke(i);
        }
    }

    private bool AllowsSlotType(SlotType allowedSlotTypes)
    {
        return (allowedSlotTypes & GetGridSlotType()) != 0;
    }

    private SlotType GetGridSlotType()
    {
        switch (GridType)
        {
            case InventoryGridType.Equipment:
                return SlotType.Equipment;
            case InventoryGridType.NormalStorage:
                return SlotType.NormalStorage;
            case InventoryGridType.SafeBox:
                return SlotType.SafeBox;
            case InventoryGridType.Warehouse:
                return SlotType.Warehouse;
            default:
                return SlotType.None;
        }
    }

    private int GetMaxStack(ItemDefinition definition)
    {
        return Math.Max(1, definition.maxStack);
    }

    private bool IsValidIndex(int index)
    {
        return index >= 0 && index < SlotCount;
    }

    private bool IsActiveIndex(int index)
    {
        return index >= 0 && index < Capacity && index < SlotCount;
    }

    private InventorySlotData SanitizeSlot(InventorySlotData data, bool isOverflow)
    {
        if (data == null || string.IsNullOrEmpty(data.itemID) || data.count <= 0)
            return CreateEmptySlot(isOverflow);

        InventorySlotData slot = data.Clone();
        slot.isOverflow = isOverflow;
        if (slot.remainingShots == 0)
            slot.remainingShots = -1;

        return slot;
    }

    private InventorySlotData CreateFilledSlot(ItemDefinition definition, int count, bool isOverflow)
    {
        int remainingShots = -1;
        if (definition.itemType == ItemType.Weapon && definition.weaponData != null)
            remainingShots = definition.weaponData.maxShots;

        return new InventorySlotData
        {
            itemID = definition.itemID,
            count = count,
            remainingShots = remainingShots,
            isOverflow = isOverflow
        };
    }

    private InventorySlotData CreateEmptySlot(bool isOverflow)
    {
        return new InventorySlotData
        {
            itemID = string.Empty,
            count = 0,
            remainingShots = -1,
            isOverflow = isOverflow
        };
    }
}
