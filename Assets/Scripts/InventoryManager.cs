using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    public const int QUICK_BAR_SIZE = 4;
    public const int EQUIPMENT_CAPACITY = 2;
    public const int NORMAL_STORAGE_DEFAULT_CAPACITY = 15;
    public const int SAFE_BOX_DEFAULT_CAPACITY = 4;
    public const int WAREHOUSE_DEFAULT_CAPACITY = 100;

    public ItemDatabaseSO itemDatabase;
    public PlayerDataSO playerData;

    public InventoryGrid EquipmentGrid { get; private set; }
    public InventoryGrid NormalStorageGrid { get; private set; }
    public InventoryGrid SafeBoxGrid { get; private set; }
    public InventoryGrid WarehouseGrid { get; private set; }

    public List<QuickBarSlotData> QuickBarBindings { get; private set; }

    public event Action<InventoryGridType, int> SlotChanged;
    public event Action<InventoryGridType> GridResized;
    public event Action<int> QuickBarChanged;
    public event Action<string, int> PickupFailed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeGrids();
        InitializeQuickBar();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            PrintAllGridStates();

        if (Input.GetKeyDown(KeyCode.F2))
            PickupItem("weapon_pistol", 1);

        if (Input.GetKeyDown(KeyCode.F3))
            PickupItem("item_medkit", 1);

        if (Input.GetKeyDown(KeyCode.F4))
            PickupItem("currency", 500);

        if (Input.GetKeyDown(KeyCode.F5))
            SaveManager.Instance?.SaveGame();

        if (Input.GetKeyDown(KeyCode.F6))
            SaveManager.Instance?.LoadGame();

        if (Input.GetKeyDown(KeyCode.F7))
        {
            OnExtractSuccess();
            PrintAllGridStates();
        }

        if (Input.GetKeyDown(KeyCode.F8))
        {
            OnExtractFailed();
            PrintAllGridStates();
        }

        if (Input.GetKeyDown(KeyCode.F9))
            PrintQuickBarState();
    }

    private void InitializeGrids()
    {
        int normalCapacity = playerData != null ? playerData.normalStorageCapacity : NORMAL_STORAGE_DEFAULT_CAPACITY;
        int safeCapacity = playerData != null ? playerData.safeBoxCapacity : SAFE_BOX_DEFAULT_CAPACITY;
        int warehouseCapacity = playerData != null ? playerData.warehouseCapacity : WAREHOUSE_DEFAULT_CAPACITY;

        EquipmentGrid = new InventoryGrid(InventoryGridType.Equipment, EQUIPMENT_CAPACITY, itemDatabase);
        NormalStorageGrid = new InventoryGrid(InventoryGridType.NormalStorage, normalCapacity, itemDatabase);
        SafeBoxGrid = new InventoryGrid(InventoryGridType.SafeBox, safeCapacity, itemDatabase);
        WarehouseGrid = new InventoryGrid(InventoryGridType.Warehouse, warehouseCapacity, itemDatabase);

        BindGridEvents(EquipmentGrid, InventoryGridType.Equipment);
        BindGridEvents(NormalStorageGrid, InventoryGridType.NormalStorage);
        BindGridEvents(SafeBoxGrid, InventoryGridType.SafeBox);
        BindGridEvents(WarehouseGrid, InventoryGridType.Warehouse);
    }

    private void InitializeQuickBar()
    {
        QuickBarBindings = new List<QuickBarSlotData>(QUICK_BAR_SIZE);
        for (int i = 0; i < QUICK_BAR_SIZE; i++)
        {
            QuickBarBindings.Add(new QuickBarSlotData
            {
                boundItemID = string.Empty,
                slotIndex = i
            });
        }
    }

    public bool PickupItem(string itemID, int amount)
    {
        ItemDefinition definition = itemDatabase != null ? itemDatabase.GetItem(itemID) : null;
        if (definition == null || amount <= 0)
            return false;

        int remainder = amount;

        switch (definition.itemType)
        {
            case ItemType.Weapon:
                remainder = TryAddAcrossGrids(itemID, remainder, EquipmentGrid, NormalStorageGrid, SafeBoxGrid);
                break;
            case ItemType.Currency:
            case ItemType.UsableItem:
            case ItemType.MaterialItem:
                remainder = TryAddAcrossGrids(itemID, remainder, NormalStorageGrid, SafeBoxGrid);
                break;
        }

        if (remainder > 0)
        {
            Debug.LogWarning($"[InventoryManager] Backpack full, failed to pick up {definition.itemName} x{remainder}");
            PickupFailed?.Invoke(itemID, remainder);
            return false;
        }

        Debug.Log($"Picked up {definition.itemName} x{amount}");
        return true;
    }

    public bool RemoveItemFromBackpack(string itemID, int amount)
    {
        if (amount <= 0)
            return false;

        int total = GetBackpackItemCount(itemID);
        if (total < amount)
            return false;

        int normalCount = NormalStorageGrid.GetItemCount(itemID);
        int consumeFromNormal = Mathf.Min(normalCount, amount);
        int remaining = amount - consumeFromNormal;

        if (consumeFromNormal > 0)
            NormalStorageGrid.RemoveItem(itemID, consumeFromNormal);

        if (remaining > 0)
            SafeBoxGrid.RemoveItem(itemID, remaining);

        return true;
    }

    public int GetBackpackItemCount(string itemID)
    {
        return NormalStorageGrid.GetItemCount(itemID) + SafeBoxGrid.GetItemCount(itemID);
    }

    public int GetTotalItemCount(string itemID)
    {
        return EquipmentGrid.GetItemCount(itemID)
            + NormalStorageGrid.GetItemCount(itemID)
            + SafeBoxGrid.GetItemCount(itemID)
            + WarehouseGrid.GetItemCount(itemID);
    }

    public void BindQuickBarSlot(int slotIndex, string itemID)
    {
        if (!IsValidQuickBarIndex(slotIndex))
            return;

        ItemDefinition definition = itemDatabase != null ? itemDatabase.GetItem(itemID) : null;
        if (definition == null || definition.itemType != ItemType.UsableItem)
            return;

        QuickBarBindings[slotIndex].boundItemID = itemID;
        QuickBarChanged?.Invoke(slotIndex);
    }

    public void UnbindQuickBarSlot(int slotIndex)
    {
        if (!IsValidQuickBarIndex(slotIndex))
            return;

        QuickBarBindings[slotIndex].boundItemID = string.Empty;
        QuickBarChanged?.Invoke(slotIndex);
    }

    public string GetQuickBarBoundItemID(int slotIndex)
    {
        if (!IsValidQuickBarIndex(slotIndex))
            return string.Empty;

        return QuickBarBindings[slotIndex].boundItemID;
    }

    public int GetQuickBarAvailableCount(int slotIndex)
    {
        string boundItemID = GetQuickBarBoundItemID(slotIndex);
        if (string.IsNullOrEmpty(boundItemID))
            return 0;

        return GetBackpackItemCount(boundItemID);
    }

    public InventorySlotData GetSlotData(InventoryGridType gridType, int slotIndex)
    {
        InventoryGrid grid = GetGrid(gridType);
        if (grid == null || slotIndex < 0 || slotIndex >= grid.SlotCount)
            return null;

        return grid.GetSlot(slotIndex);
    }

    public InventoryGrid GetGrid(InventoryGridType gridType)
    {
        switch (gridType)
        {
            case InventoryGridType.Equipment:
                return EquipmentGrid;
            case InventoryGridType.NormalStorage:
                return NormalStorageGrid;
            case InventoryGridType.SafeBox:
                return SafeBoxGrid;
            case InventoryGridType.Warehouse:
                return WarehouseGrid;
            default:
                return null;
        }
    }

    public ItemDefinition GetItemDefinition(string itemID)
    {
        return itemDatabase != null ? itemDatabase.GetItem(itemID) : null;
    }

    public bool MoveOrSwapInGrid(InventoryGridType gridType, int fromIndex, int toIndex)
    {
        InventoryGrid grid = GetGrid(gridType);
        if (grid == null || fromIndex == toIndex)
            return false;

        InventorySlotData fromSlot = grid.GetSlot(fromIndex);
        InventorySlotData toSlot = grid.GetSlot(toIndex);
        if (fromSlot == null || fromSlot.IsEmpty() || toSlot == null)
            return false;

        if (toSlot.IsEmpty())
        {
            if (!grid.CanPlaceItem(fromSlot.itemID, toIndex))
                return false;

            grid.MoveSlot(fromIndex, toIndex, grid);
            return true;
        }

        if (fromSlot.itemID == toSlot.itemID)
        {
            ItemDefinition definition = GetItemDefinition(fromSlot.itemID);
            if (definition == null)
                return false;

            int maxStack = Mathf.Max(1, definition.maxStack);
            int canStack = maxStack - toSlot.count;
            if (canStack <= 0)
                return false;

            int transfer = Mathf.Min(fromSlot.count, canStack);
            InventorySlotData mergedTarget = toSlot.Clone();
            mergedTarget.count += transfer;
            grid.SetSlot(toIndex, mergedTarget);

            if (fromSlot.count == transfer)
                grid.SetSlot(fromIndex, new InventorySlotData());
            else
            {
                InventorySlotData remainingSource = fromSlot.Clone();
                remainingSource.count -= transfer;
                grid.SetSlot(fromIndex, remainingSource);
            }

            return true;
        }

        if (!grid.CanPlaceItem(fromSlot.itemID, toIndex) && !toSlot.IsEmpty())
        {
            bool canSwap = CanPlaceIgnoringCurrent(grid, fromIndex, toSlot.itemID)
                && CanPlaceIgnoringCurrent(grid, toIndex, fromSlot.itemID);
            if (!canSwap)
                return false;
        }

        grid.SwapSlots(fromIndex, grid, toIndex);
        return true;
    }

    public bool MoveOrSwapCrossGrid(InventoryGridType fromGridType, int fromIndex,
        InventoryGridType toGridType, int toIndex)
    {
        InventoryGrid fromGrid = GetGrid(fromGridType);
        InventoryGrid toGrid = GetGrid(toGridType);
        if (fromGrid == null || toGrid == null)
            return false;

        InventorySlotData fromSlot = fromGrid.GetSlot(fromIndex);
        InventorySlotData toSlot = toGrid.GetSlot(toIndex);
        if (fromSlot == null || fromSlot.IsEmpty() || toSlot == null)
            return false;

        if (toSlot.IsEmpty())
        {
            if (!toGrid.CanPlaceItem(fromSlot.itemID, toIndex))
                return false;

            fromGrid.MoveSlot(fromIndex, toIndex, toGrid);
            return true;
        }

        if (fromSlot.itemID == toSlot.itemID)
        {
            ItemDefinition definition = GetItemDefinition(fromSlot.itemID);
            if (definition == null)
                return false;

            int maxStack = Mathf.Max(1, definition.maxStack);
            int canStack = maxStack - toSlot.count;
            if (canStack <= 0)
                return false;

            int transfer = Mathf.Min(fromSlot.count, canStack);
            InventorySlotData mergedTarget = toSlot.Clone();
            mergedTarget.count += transfer;
            toGrid.SetSlot(toIndex, mergedTarget);

            if (fromSlot.count == transfer)
                fromGrid.SetSlot(fromIndex, new InventorySlotData());
            else
            {
                InventorySlotData remainingSource = fromSlot.Clone();
                remainingSource.count -= transfer;
                fromGrid.SetSlot(fromIndex, remainingSource);
            }

            return true;
        }

        bool fromCanReceiveTarget = CanPlaceIgnoringCurrent(fromGrid, fromIndex, toSlot.itemID);
        bool toCanReceiveSource = CanPlaceIgnoringCurrent(toGrid, toIndex, fromSlot.itemID);
        if (!fromCanReceiveTarget || !toCanReceiveSource)
            return false;

        fromGrid.SetSlot(fromIndex, toSlot.Clone());
        toGrid.SetSlot(toIndex, fromSlot.Clone());
        return true;
    }

    public bool RemoveItemFromSlot(InventoryGridType gridType, int slotIndex, int amount)
    {
        InventoryGrid grid = GetGrid(gridType);
        InventorySlotData slot = grid != null ? grid.GetSlot(slotIndex) : null;
        if (grid == null || slot == null || slot.IsEmpty() || amount <= 0)
            return false;

        if (amount >= slot.count)
        {
            grid.SetSlot(slotIndex, new InventorySlotData());
            return true;
        }

        InventorySlotData remaining = slot.Clone();
        remaining.count -= amount;
        grid.SetSlot(slotIndex, remaining);
        return true;
    }

    public void OnExtractSuccess()
    {
        Debug.Log("Extract success, all items retained");
    }

    public void OnExtractFailed()
    {
        EquipmentGrid.Clear();
        NormalStorageGrid.Clear();
        Debug.Log("Extract failed, lost equipment and normal storage items");
    }

    public BackpackSaveData ToSaveData()
    {
        return new BackpackSaveData
        {
            equipmentSlots = EquipmentGrid.GetAllSlots(),
            normalStorageSlots = NormalStorageGrid.GetAllSlots(),
            safeBoxSlots = SafeBoxGrid.GetAllSlots(),
            warehouseSlots = WarehouseGrid.GetAllSlots(),
            quickBarSlots = CloneQuickBarBindings()
        };
    }

    public void LoadFromSaveData(BackpackSaveData data)
    {
        ResizeGridsFromPlayerData();

        if (data == null)
        {
            EquipmentGrid.Clear();
            NormalStorageGrid.Clear();
            SafeBoxGrid.Clear();
            WarehouseGrid.Clear();
            InitializeQuickBar();
            NotifyAllQuickBarChanged();
            return;
        }

        EquipmentGrid.LoadFromSlotData(data.equipmentSlots);
        NormalStorageGrid.LoadFromSlotData(data.normalStorageSlots);
        SafeBoxGrid.LoadFromSlotData(data.safeBoxSlots);
        WarehouseGrid.LoadFromSlotData(data.warehouseSlots);

        if (data.quickBarSlots != null && data.quickBarSlots.Count == QUICK_BAR_SIZE)
        {
            QuickBarBindings = new List<QuickBarSlotData>(QUICK_BAR_SIZE);
            for (int i = 0; i < data.quickBarSlots.Count; i++)
            {
                QuickBarSlotData source = data.quickBarSlots[i];
                QuickBarBindings.Add(new QuickBarSlotData
                {
                    boundItemID = source != null ? source.boundItemID : string.Empty,
                    slotIndex = i
                });
            }
        }
        else
        {
            InitializeQuickBar();
        }

        NotifyAllQuickBarChanged();
    }

    public void DecrementWeaponShots()
    {
        int activeIndex = playerData != null ? Mathf.Clamp(playerData.activeEquipmentIndex, 0, EQUIPMENT_CAPACITY - 1) : 0;
        InventorySlotData slot = EquipmentGrid.GetSlot(activeIndex);
        if (slot == null || slot.IsEmpty() || slot.remainingShots < 0)
            return;

        if (slot.remainingShots > 0)
            slot.remainingShots--;

        if (slot.remainingShots == 0)
        {
            EquipmentGrid.SetSlot(activeIndex, new InventorySlotData());
            Debug.Log("Weapon destroyed: out of ammo");
            return;
        }

        EquipmentGrid.SetSlot(activeIndex, slot.Clone());
    }

    private void BindGridEvents(InventoryGrid grid, InventoryGridType gridType)
    {
        grid.SlotChanged += index => SlotChanged?.Invoke(gridType, index);
        grid.GridResized += () => GridResized?.Invoke(gridType);
    }

    private bool CanPlaceIgnoringCurrent(InventoryGrid grid, int slotIndex, string itemID)
    {
        if (grid == null || string.IsNullOrEmpty(itemID))
            return false;

        InventorySlotData original = grid.GetSlot(slotIndex);
        if (original == null)
            return false;

        grid.SetSlot(slotIndex, new InventorySlotData());
        bool canPlace = grid.CanPlaceItem(itemID, slotIndex);
        grid.SetSlot(slotIndex, original.Clone());
        return canPlace;
    }

    private int TryAddAcrossGrids(string itemID, int amount, params InventoryGrid[] grids)
    {
        int remainder = amount;

        for (int i = 0; i < grids.Length && remainder > 0; i++)
        {
            InventoryGrid grid = grids[i];
            if (grid == null)
                continue;

            grid.AddItem(itemID, remainder, out remainder);
        }

        return remainder;
    }

    private void ResizeGridsFromPlayerData()
    {
        int normalCapacity = playerData != null ? playerData.normalStorageCapacity : NORMAL_STORAGE_DEFAULT_CAPACITY;
        int safeCapacity = playerData != null ? playerData.safeBoxCapacity : SAFE_BOX_DEFAULT_CAPACITY;
        int warehouseCapacity = playerData != null ? playerData.warehouseCapacity : WAREHOUSE_DEFAULT_CAPACITY;

        NormalStorageGrid.Resize(normalCapacity);
        SafeBoxGrid.Resize(safeCapacity);
        WarehouseGrid.Resize(warehouseCapacity);
    }

    private bool IsValidQuickBarIndex(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < QUICK_BAR_SIZE;
    }

    private List<QuickBarSlotData> CloneQuickBarBindings()
    {
        List<QuickBarSlotData> result = new List<QuickBarSlotData>(QuickBarBindings.Count);
        for (int i = 0; i < QuickBarBindings.Count; i++)
        {
            result.Add(new QuickBarSlotData
            {
                boundItemID = QuickBarBindings[i].boundItemID,
                slotIndex = QuickBarBindings[i].slotIndex
            });
        }

        return result;
    }

    private void NotifyAllQuickBarChanged()
    {
        for (int i = 0; i < QUICK_BAR_SIZE; i++)
            QuickBarChanged?.Invoke(i);
    }

    private void PrintQuickBarState()
    {
        for (int i = 0; i < QuickBarBindings.Count; i++)
            Debug.Log($"QuickBar[{i}]: {QuickBarBindings[i].boundItemID}");
    }

    private void PrintAllGridStates()
    {
        Debug.Log($"Equipment: {FormatGrid(EquipmentGrid)}");
        Debug.Log($"Normal: {FormatGrid(NormalStorageGrid)}");
        Debug.Log($"Safe: {FormatGrid(SafeBoxGrid)}");
        Debug.Log($"Warehouse: {FormatGrid(WarehouseGrid)}");
    }

    private string FormatGrid(InventoryGrid grid)
    {
        List<InventorySlotData> slots = grid.GetAllSlots();
        List<string> formatted = new List<string>(slots.Count);

        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlotData slot = slots[i];
            if (slot.IsEmpty())
            {
                formatted.Add($"[{i}:Empty]");
                continue;
            }

            formatted.Add($"[{i}:{slot.itemID} x{slot.count}, shots={slot.remainingShots}, overflow={slot.isOverflow}]");
        }

        return string.Join(", ", formatted);
    }
}
