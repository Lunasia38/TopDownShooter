using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WarehousePanelUI : MonoBehaviour
{
    [SerializeField] private GameObject slotPrefab;
    [SerializeField] private Transform gridRoot;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private int prewarmSlotCount = 120;

    private readonly List<InventorySlotUI> _warehouseSlots = new List<InventorySlotUI>();

    public IReadOnlyList<InventorySlotUI> WarehouseSlots => _warehouseSlots;

    public void InitializeSlots()
    {
        if (slotPrefab == null || gridRoot == null)
            return;

        int totalCount = Mathf.Max(prewarmSlotCount,
            InventoryManager.Instance != null && InventoryManager.Instance.WarehouseGrid != null
                ? InventoryManager.Instance.WarehouseGrid.SlotCount
                : InventoryManager.WAREHOUSE_DEFAULT_CAPACITY);

        while (_warehouseSlots.Count < totalCount)
        {
            GameObject slotObject = Instantiate(slotPrefab, gridRoot);
            InventorySlotUI slotUI = slotObject.GetComponent<InventorySlotUI>();
            if (slotUI == null)
                return;

            _warehouseSlots.Add(slotUI);
        }

        RebuildGrid(InventoryGridType.Warehouse);
    }

    public void RebuildGrid(InventoryGridType gridType)
    {
        if (gridType != InventoryGridType.Warehouse || InventoryManager.Instance == null || InventoryManager.Instance.WarehouseGrid == null)
            return;

        int activeCount = InventoryManager.Instance.WarehouseGrid.SlotCount;
        for (int i = 0; i < _warehouseSlots.Count; i++)
        {
            bool active = i < activeCount;
            _warehouseSlots[i].gameObject.SetActive(active);
            if (active)
                _warehouseSlots[i].Initialize(InventoryGridType.Warehouse, i);
        }

        RefreshAll();
    }

    public void RefreshSlot(int slotIndex)
    {
        if (InventoryManager.Instance == null || slotIndex < 0 || slotIndex >= _warehouseSlots.Count)
            return;

        _warehouseSlots[slotIndex].Refresh(InventoryManager.Instance.GetSlotData(InventoryGridType.Warehouse, slotIndex));
    }

    public void RefreshAll()
    {
        if (InventoryManager.Instance == null)
            return;

        for (int i = 0; i < _warehouseSlots.Count; i++)
        {
            if (!_warehouseSlots[i].gameObject.activeSelf)
                continue;

            _warehouseSlots[i].Refresh(InventoryManager.Instance.GetSlotData(InventoryGridType.Warehouse, i));
        }
    }

    public void Show(bool visible)
    {
        gameObject.SetActive(visible);
        if (visible)
            RefreshAll();
    }
}
