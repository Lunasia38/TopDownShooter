using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BackpackPanelUI : MonoBehaviour
{
    [SerializeField] private GameObject slotPrefab;
    [SerializeField] private Transform equipmentGridRoot;
    [SerializeField] private Transform normalStorageGridRoot;
    [SerializeField] private Transform safeBoxGridRoot;
    [SerializeField] private ScrollRect normalStorageScrollRect;

    private readonly List<InventorySlotUI> _equipmentSlots = new List<InventorySlotUI>();
    private readonly List<InventorySlotUI> _normalStorageSlots = new List<InventorySlotUI>();
    private readonly List<InventorySlotUI> _safeBoxSlots = new List<InventorySlotUI>();

    public IReadOnlyList<InventorySlotUI> EquipmentSlots => _equipmentSlots;
    public IReadOnlyList<InventorySlotUI> NormalStorageSlots => _normalStorageSlots;
    public IReadOnlyList<InventorySlotUI> SafeBoxSlots => _safeBoxSlots;

    public void InitializeSlots()
    {
        CreateOrReuseSlots(_equipmentSlots, equipmentGridRoot, InventoryGridType.Equipment, InventoryManager.EQUIPMENT_CAPACITY);
        int normalCount = InventoryManager.Instance != null && InventoryManager.Instance.NormalStorageGrid != null
            ? InventoryManager.Instance.NormalStorageGrid.SlotCount
            : InventoryManager.NORMAL_STORAGE_DEFAULT_CAPACITY;
        CreateOrReuseSlots(_normalStorageSlots, normalStorageGridRoot, InventoryGridType.NormalStorage, normalCount);

        int safeCount = InventoryManager.Instance != null && InventoryManager.Instance.SafeBoxGrid != null
            ? InventoryManager.Instance.SafeBoxGrid.SlotCount
            : InventoryManager.SAFE_BOX_DEFAULT_CAPACITY;
        CreateOrReuseSlots(_safeBoxSlots, safeBoxGridRoot, InventoryGridType.SafeBox, safeCount);
        RefreshAll();
    }

    public void RefreshSlot(InventoryGridType gridType, int slotIndex)
    {
        List<InventorySlotUI> slots = GetSlots(gridType);
        if (slots == null || InventoryManager.Instance == null || slotIndex < 0 || slotIndex >= slots.Count)
            return;

        slots[slotIndex].Refresh(InventoryManager.Instance.GetSlotData(gridType, slotIndex));
    }

    public void RefreshAll()
    {
        RefreshGrid(_equipmentSlots, InventoryGridType.Equipment);
        RefreshGrid(_normalStorageSlots, InventoryGridType.NormalStorage);
        RefreshGrid(_safeBoxSlots, InventoryGridType.SafeBox);
    }

    public void RebuildGrid(InventoryGridType gridType)
    {
        InventoryGrid grid = InventoryManager.Instance != null ? InventoryManager.Instance.GetGrid(gridType) : null;
        if (grid == null)
            return;

        switch (gridType)
        {
            case InventoryGridType.Equipment:
                CreateOrReuseSlots(_equipmentSlots, equipmentGridRoot, gridType, grid.SlotCount);
                break;
            case InventoryGridType.NormalStorage:
                CreateOrReuseSlots(_normalStorageSlots, normalStorageGridRoot, gridType, grid.SlotCount);
                break;
            case InventoryGridType.SafeBox:
                CreateOrReuseSlots(_safeBoxSlots, safeBoxGridRoot, gridType, grid.SlotCount);
                break;
        }

        RefreshAll();
    }

    private void CreateOrReuseSlots(List<InventorySlotUI> slots, Transform parent, InventoryGridType gridType, int count)
    {
        if (slotPrefab == null || parent == null)
            return;

        while (slots.Count < count)
        {
            GameObject slotObject = Instantiate(slotPrefab, parent);
            InventorySlotUI slotUI = slotObject.GetComponent<InventorySlotUI>();
            if (slotUI == null)
                return;

            slots.Add(slotUI);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            bool active = i < count;
            slots[i].gameObject.SetActive(active);
            if (active)
                slots[i].Initialize(gridType, i);
        }
    }

    private void RefreshGrid(List<InventorySlotUI> slots, InventoryGridType gridType)
    {
        if (InventoryManager.Instance == null)
            return;

        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].gameObject.activeSelf)
                continue;

            slots[i].Refresh(InventoryManager.Instance.GetSlotData(gridType, i));
        }
    }

    private List<InventorySlotUI> GetSlots(InventoryGridType gridType)
    {
        switch (gridType)
        {
            case InventoryGridType.Equipment:
                return _equipmentSlots;
            case InventoryGridType.NormalStorage:
                return _normalStorageSlots;
            case InventoryGridType.SafeBox:
                return _safeBoxSlots;
            default:
                return null;
        }
    }
}
