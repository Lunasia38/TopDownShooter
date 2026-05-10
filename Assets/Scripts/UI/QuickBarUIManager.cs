using System.Collections.Generic;
using UnityEngine;

public class QuickBarUIManager : MonoBehaviour
{
    public static QuickBarUIManager Instance { get; private set; }

    [SerializeField] private QuickBarSlotUI[] quickBarSlots;
    [SerializeField] private GameObject quickBarSlotPrefab;
    [SerializeField] private Transform slotRoot;
    [SerializeField] private ItemUseProgressBar itemUseProgressBar;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Health playerHealth;

    private readonly List<QuickBarSlotUI> _runtimeSlots = new List<QuickBarSlotUI>();
    private bool _isUsingItem;
    private string _currentItemID = string.Empty;
    private float _useElapsedTime;
    private float _useTotalTime;
    private float _currentSlowMultiplier = 1f;

    public bool IsUsingItem => _isUsingItem;
    public float CurrentSlowMultiplier => _currentSlowMultiplier;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerHealth == null && playerMovement != null)
            playerHealth = playerMovement.GetComponent<Health>();

        EnsureSlots();
        RefreshAll();
    }

    private void OnEnable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.QuickBarChanged -= OnQuickBarChanged;
            InventoryManager.Instance.QuickBarChanged += OnQuickBarChanged;
            InventoryManager.Instance.SlotChanged -= OnSlotChanged;
            InventoryManager.Instance.SlotChanged += OnSlotChanged;
        }
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.QuickBarChanged -= OnQuickBarChanged;
            InventoryManager.Instance.SlotChanged -= OnSlotChanged;
        }
    }

    private void Update()
    {
        if (BackpackUIManager.Instance != null && BackpackUIManager.Instance.IsBackpackOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Alpha3)) TryUseQuickBarItem(0);
        if (Input.GetKeyDown(KeyCode.Alpha4)) TryUseQuickBarItem(1);
        if (Input.GetKeyDown(KeyCode.Alpha5)) TryUseQuickBarItem(2);
        if (Input.GetKeyDown(KeyCode.Alpha6)) TryUseQuickBarItem(3);

        if (!_isUsingItem)
            return;

        _useElapsedTime += Time.deltaTime;
        float progress = _useTotalTime <= Mathf.Epsilon ? 1f : Mathf.Clamp01(_useElapsedTime / _useTotalTime);
        itemUseProgressBar?.UpdateProgress(progress);
        if (progress >= 1f)
            CompleteItemUse();
    }

    public void TryUseQuickBarItem(int slotIndex)
    {
        if (InventoryManager.Instance == null || slotIndex < 0 || slotIndex >= InventoryManager.QUICK_BAR_SIZE)
            return;

        if (_isUsingItem)
            CancelCurrentItemUse();

        string itemID = InventoryManager.Instance.GetQuickBarBoundItemID(slotIndex);
        if (string.IsNullOrEmpty(itemID) || InventoryManager.Instance.GetQuickBarAvailableCount(slotIndex) <= 0)
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(itemID);
        if (definition == null || definition.usableItemData == null)
            return;

        _isUsingItem = true;
        _currentItemID = itemID;
        _useElapsedTime = 0f;
        _useTotalTime = Mathf.Max(0.01f, definition.usableItemData.useTime);
        _currentSlowMultiplier = Mathf.Clamp01(definition.usableItemData.slowDuringUse);
        itemUseProgressBar?.Show(_useTotalTime, definition.itemName);
    }

    public void CancelCurrentItemUse()
    {
        _isUsingItem = false;
        _currentItemID = string.Empty;
        _useElapsedTime = 0f;
        _useTotalTime = 0f;
        _currentSlowMultiplier = 1f;
        itemUseProgressBar?.Hide();
    }

    public void RefreshAll()
    {
        EnsureSlots();
        for (int i = 0; i < _runtimeSlots.Count; i++)
            _runtimeSlots[i]?.Refresh();
    }

    private void CompleteItemUse()
    {
        if (InventoryManager.Instance == null)
        {
            CancelCurrentItemUse();
            return;
        }

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(_currentItemID);
        if (definition == null || definition.usableItemData == null)
        {
            CancelCurrentItemUse();
            return;
        }

        switch (definition.usableItemData.effectType)
        {
            case EffectType.Heal:
                playerHealth?.Heal(definition.usableItemData.effectValue);
                break;
            case EffectType.ThrowDamage:
                Debug.Log($"Reserved throw item effect: {definition.itemID}");
                break;
            case EffectType.BuffSpeed:
                Debug.Log($"Reserved speed buff effect: {definition.itemID}");
                break;
        }

        InventoryManager.Instance.RemoveItemFromBackpack(_currentItemID, 1);
        RefreshAll();
        CancelCurrentItemUse();
    }

    private void EnsureSlots()
    {
        if (_runtimeSlots.Count > 0)
            return;

        if (quickBarSlots != null && quickBarSlots.Length > 0)
        {
            for (int i = 0; i < quickBarSlots.Length; i++)
            {
                if (quickBarSlots[i] == null)
                    continue;

                quickBarSlots[i].Initialize(i);
                _runtimeSlots.Add(quickBarSlots[i]);
            }
            return;
        }

        if (quickBarSlotPrefab == null || slotRoot == null)
            return;

        for (int i = 0; i < InventoryManager.QUICK_BAR_SIZE; i++)
        {
            GameObject slotObject = Instantiate(quickBarSlotPrefab, slotRoot);
            QuickBarSlotUI slotUI = slotObject.GetComponent<QuickBarSlotUI>();
            if (slotUI == null)
                continue;

            slotUI.Initialize(i);
            _runtimeSlots.Add(slotUI);
        }
    }

    private void OnQuickBarChanged(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < _runtimeSlots.Count)
            _runtimeSlots[slotIndex]?.Refresh();
    }

    private void OnSlotChanged(InventoryGridType gridType, int slotIndex)
    {
        if (gridType == InventoryGridType.NormalStorage || gridType == InventoryGridType.SafeBox)
            RefreshAll();
    }
}
