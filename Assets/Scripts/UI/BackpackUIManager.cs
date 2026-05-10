using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BackpackUIManager : MonoBehaviour
{
    public static BackpackUIManager Instance { get; private set; }
    public static InventorySlotUI CurrentDragSource => InventorySlotUI.DragSource;

    [SerializeField] private Canvas backpackCanvas;
    [SerializeField] private BackpackPanelUI backpackPanel;
    [SerializeField] private WarehousePanelUI warehousePanel;
    [SerializeField] private DiscardZoneUI discardZone;
    [SerializeField] private AmountSelectPanelUI amountSelectPanel;
    [SerializeField] private ContextMenuPanelUI contextMenuPanel;
    [SerializeField] private TooltipUI tooltipPanel;
    [SerializeField] private GameObject fullBagHint;
    [SerializeField] private GameObject worldItemPrefab;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Image externalDragGhostImage;
    [SerializeField] private RectTransform externalDragGhostRect;
    [SerializeField] private Button backgroundDimButton;
    [SerializeField] private float fullBagHintDuration = 2f;
    [SerializeField] private GameObject backpackRoot;

    private bool _isBackpackOpen;
    private bool _isInHideout;
    private Coroutine _fullBagHintCoroutine;

    public Canvas RootCanvas => backpackCanvas;
    public bool IsBackpackOpen => _isBackpackOpen;
    public bool IsInHideout => _isInHideout;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (backpackCanvas == null)
            backpackCanvas = GetComponent<Canvas>();
        if (backpackCanvas != null)
            backpackCanvas.sortingOrder = 100;
        if (externalDragGhostImage != null)
            externalDragGhostImage.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        backpackPanel?.InitializeSlots();
        warehousePanel?.InitializeSlots();
        warehousePanel?.Show(false);
        SetBackpackVisible(false);

        if (backgroundDimButton != null)
            backgroundDimButton.onClick.AddListener(CloseBackpack);
    }

    private void OnEnable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.SlotChanged -= OnSlotChanged;
            InventoryManager.Instance.SlotChanged += OnSlotChanged;
            InventoryManager.Instance.GridResized -= OnGridResized;
            InventoryManager.Instance.GridResized += OnGridResized;
            InventoryManager.Instance.PickupFailed -= OnPickupFailed;
            InventoryManager.Instance.PickupFailed += OnPickupFailed;
        }
    }

    private void OnDisable()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.SlotChanged -= OnSlotChanged;
            InventoryManager.Instance.GridResized -= OnGridResized;
            InventoryManager.Instance.PickupFailed -= OnPickupFailed;
        }

        if (Time.timeScale == 0f)
            Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.B))
            ToggleBackpack();
    }

    public void ToggleBackpack()
    {
        if (_isBackpackOpen)
            CloseBackpack();
        else
            OpenBackpack();
    }

    public void OpenBackpack()
    {
        _isBackpackOpen = true;
        SetBackpackVisible(true);
        backpackPanel?.RefreshAll();
        warehousePanel?.Show(_isInHideout);
        if (!_isInHideout)
            Time.timeScale = 0f;
    }

    public void CloseBackpack()
    {
        _isBackpackOpen = false;
        SetBackpackVisible(false);
        contextMenuPanel?.Hide();
        amountSelectPanel?.Hide();
        tooltipPanel?.Hide();
        EndExternalDragGhost();
        InventorySlotUI.HideDragGhost();
        if (!_isInHideout)
            Time.timeScale = 1f;
    }

    public void SetHideoutMode(bool isInHideout)
    {
        _isInHideout = isInHideout;
        warehousePanel?.Show(_isBackpackOpen && _isInHideout);
    }

    public void ShowContextMenu(InventoryGridType gridType, int slotIndex, Vector2 position)
    {
        contextMenuPanel?.Show(gridType, slotIndex, position);
    }

    public void ShowTooltip(ItemDefinition definition, InventorySlotData slotData, Vector2 position)
    {
        tooltipPanel?.Show(definition, slotData, position);
    }

    public void HideTooltip()
    {
        tooltipPanel?.Hide();
    }

    public void ShowAmountSelectPanel(InventoryGridType gridType, int slotIndex, int maxAmount,
        System.Action<InventoryGridType, int, int> onConfirm)
    {
        amountSelectPanel?.Show(gridType, slotIndex, maxAmount, onConfirm);
    }

    public void HandleDrop(InventorySlotUI source, InventorySlotUI target)
    {
        if (InventoryManager.Instance == null || source == null || target == null)
            return;

        bool moved = source.GridType == target.GridType
            ? InventoryManager.Instance.MoveOrSwapInGrid(target.GridType, source.SlotIndex, target.SlotIndex)
            : InventoryManager.Instance.MoveOrSwapCrossGrid(source.GridType, source.SlotIndex, target.GridType, target.SlotIndex);

        if (moved)
        {
            RefreshSlot(source.GridType, source.SlotIndex);
            RefreshSlot(target.GridType, target.SlotIndex);
        }
    }

    public void OnDiscardConfirmed(InventoryGridType gridType, int slotIndex, int amount)
    {
        if (InventoryManager.Instance == null)
            return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(gridType, slotIndex);
        if (slotData == null || slotData.IsEmpty())
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(slotData.itemID);
        if (definition == null)
            return;

        int discardAmount = Mathf.Clamp(amount, 1, slotData.count);
        string itemID = slotData.itemID;
        InventoryManager.Instance.RemoveItemFromSlot(gridType, slotIndex, discardAmount);
        if (!_isInHideout)
            SpawnWorldItem(itemID, discardAmount, definition.icon);

        RefreshSlot(gridType, slotIndex);
        InventorySlotUI.HideDragGhost();
    }

    public void TryUseItemFromSlot(InventoryGridType gridType, int slotIndex)
    {
        if (InventoryManager.Instance == null || gridType == InventoryGridType.Equipment)
            return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(gridType, slotIndex);
        if (slotData == null || slotData.IsEmpty())
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(slotData.itemID);
        if (definition == null || definition.itemType != ItemType.UsableItem)
            return;

        int slot = FindOrBindQuickBarSlot(slotData.itemID);
        if (slot >= 0)
            QuickBarUIManager.Instance?.TryUseQuickBarItem(slot);
    }

    public void ShowFullBagHint()
    {
        if (fullBagHint == null)
            return;

        if (_fullBagHintCoroutine != null)
            StopCoroutine(_fullBagHintCoroutine);

        _fullBagHintCoroutine = StartCoroutine(ShowFullBagHintCoroutine());
    }

    public void BeginQuickBarDrag(Sprite icon)
    {
        if (externalDragGhostImage == null)
            return;

        externalDragGhostImage.sprite = icon;
        externalDragGhostImage.enabled = icon != null;
        externalDragGhostImage.color = new Color(1f, 1f, 1f, 0.75f);
        externalDragGhostImage.gameObject.SetActive(true);
    }

    public void UpdateExternalDragGhost(Vector2 screenPosition, Camera eventCamera)
    {
        if (externalDragGhostRect == null || backpackCanvas == null || !externalDragGhostRect.gameObject.activeSelf)
            return;

        RectTransform canvasRect = backpackCanvas.transform as RectTransform;
        if (canvasRect == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, eventCamera, out Vector2 localPosition))
            externalDragGhostRect.localPosition = localPosition;
    }

    public void EndExternalDragGhost()
    {
        if (externalDragGhostImage != null)
            externalDragGhostImage.gameObject.SetActive(false);
    }

    private void OnSlotChanged(InventoryGridType gridType, int slotIndex)
    {
        RefreshSlot(gridType, slotIndex);
    }

    private void OnGridResized(InventoryGridType gridType)
    {
        if (gridType == InventoryGridType.Warehouse)
            warehousePanel?.RebuildGrid(gridType);
        else
            backpackPanel?.RebuildGrid(gridType);
    }

    private void OnPickupFailed(string itemID, int amount)
    {
        ShowFullBagHint();
    }

    private void RefreshSlot(InventoryGridType gridType, int slotIndex)
    {
        if (gridType == InventoryGridType.Warehouse)
            warehousePanel?.RefreshSlot(slotIndex);
        else
            backpackPanel?.RefreshSlot(gridType, slotIndex);
    }

    private void SetBackpackVisible(bool visible)
    {
        if (backpackRoot != null)
        {
            backpackRoot.SetActive(visible);
        }
        else if (backpackCanvas != null)
        {
            backpackCanvas.enabled = visible;
            for (int i = 0; i < backpackCanvas.transform.childCount; i++)
                backpackCanvas.transform.GetChild(i).gameObject.SetActive(visible);
        }
        else
        {
            gameObject.SetActive(visible);
        }
    }

    private void SpawnWorldItem(string itemID, int amount, Sprite icon)
    {
        if (worldItemPrefab == null)
            return;

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement == null)
            return;

        Vector3 spawnPosition = playerMovement.transform.position + (Vector3)Random.insideUnitCircle * 0.5f;
        GameObject worldItemObject = Instantiate(worldItemPrefab, spawnPosition, Quaternion.identity);
        WorldItem worldItem = worldItemObject.GetComponent<WorldItem>();
        if (worldItem != null)
            worldItem.Initialize(itemID, amount, icon);
    }

    private int FindOrBindQuickBarSlot(string itemID)
    {
        if (InventoryManager.Instance == null)
            return -1;

        for (int i = 0; i < InventoryManager.QUICK_BAR_SIZE; i++)
        {
            if (InventoryManager.Instance.GetQuickBarBoundItemID(i) == itemID)
                return i;
        }

        for (int i = 0; i < InventoryManager.QUICK_BAR_SIZE; i++)
        {
            if (string.IsNullOrEmpty(InventoryManager.Instance.GetQuickBarBoundItemID(i)))
            {
                InventoryManager.Instance.BindQuickBarSlot(i, itemID);
                return i;
            }
        }

        return 0;
    }

    private IEnumerator ShowFullBagHintCoroutine()
    {
        fullBagHint.SetActive(true);
        float elapsed = 0f;
        while (elapsed < fullBagHintDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        fullBagHint.SetActive(false);
        _fullBagHintCoroutine = null;
    }
}
