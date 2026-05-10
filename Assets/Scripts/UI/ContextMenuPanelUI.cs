using UnityEngine;
using UnityEngine.UI;

public class ContextMenuPanelUI : MonoBehaviour
{
    [SerializeField] private Button discardButton;
    [SerializeField] private Button useButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Vector2 offset = new Vector2(16f, -16f);

    private InventoryGridType _gridType;
    private int _slotIndex;

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = transform as RectTransform;
        if (discardButton != null) discardButton.onClick.AddListener(OnDiscardClicked);
        if (useButton != null) useButton.onClick.AddListener(OnUseClicked);
        if (cancelButton != null) cancelButton.onClick.AddListener(Hide);
        Hide();
    }

    public void Show(InventoryGridType gridType, int slotIndex, Vector2 position)
    {
        _gridType = gridType;
        _slotIndex = slotIndex;

        InventorySlotData slotData = InventoryManager.Instance != null ? InventoryManager.Instance.GetSlotData(gridType, slotIndex) : null;
        ItemDefinition definition = slotData != null && !slotData.IsEmpty() && InventoryManager.Instance != null
            ? InventoryManager.Instance.GetItemDefinition(slotData.itemID)
            : null;

        bool canUse = definition != null && definition.itemType == ItemType.UsableItem;
        bool canDiscard = BackpackUIManager.Instance != null && !BackpackUIManager.Instance.IsInHideout;

        if (discardButton != null) discardButton.gameObject.SetActive(canDiscard);
        if (useButton != null) useButton.gameObject.SetActive(canUse);
        gameObject.SetActive(true);
        if (rectTransform != null)
        {
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null)
                rootCanvas = FindAnyObjectByType<Canvas>();

            Vector2 adjusted = position + offset;
            if (rootCanvas != null && rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                RectTransform canvasRect = rootCanvas.transform as RectTransform;
                if (canvasRect != null)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, adjusted, null, out Vector2 localPos);
                    float halfW = rectTransform.rect.width * 0.5f;
                    float halfH = rectTransform.rect.height * 0.5f;
                    float maxX = canvasRect.rect.width * 0.5f - halfW;
                    float maxY = canvasRect.rect.height * 0.5f - halfH;
                    localPos.x = Mathf.Clamp(localPos.x, -maxX, maxX);
                    localPos.y = Mathf.Clamp(localPos.y, -maxY, maxY);
                    rectTransform.localPosition = localPos;
                    return;
                }
            }

            rectTransform.position = adjusted;
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDiscardClicked()
    {
        Hide();
        if (BackpackUIManager.Instance == null || InventoryManager.Instance == null)
            return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(_gridType, _slotIndex);
        if (slotData == null || slotData.IsEmpty())
            return;

        if (slotData.count > 1)
            BackpackUIManager.Instance.ShowAmountSelectPanel(_gridType, _slotIndex, slotData.count, BackpackUIManager.Instance.OnDiscardConfirmed);
        else
            BackpackUIManager.Instance.OnDiscardConfirmed(_gridType, _slotIndex, 1);
    }

    private void OnUseClicked()
    {
        Hide();
        BackpackUIManager.Instance?.TryUseItemFromSlot(_gridType, _slotIndex);
    }
}
