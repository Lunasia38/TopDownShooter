using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuickBarSlotUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private Image borderImage;
    [SerializeField] private GameObject expiredOverlay;

    private int _slotIndex;
    private string _boundItemID;
    private bool _isExpired;
    private bool _draggedToTarget;

    public void Initialize(int slotIndex)
    {
        _slotIndex = slotIndex;
        CacheReferences();
        Refresh();
    }

    public void Refresh()
    {
        CacheReferences();
        _boundItemID = InventoryManager.Instance != null ? InventoryManager.Instance.GetQuickBarBoundItemID(_slotIndex) : string.Empty;
        if (string.IsNullOrEmpty(_boundItemID))
        {
            if (iconImage != null)
            {
                iconImage.enabled = false;
                iconImage.sprite = null;
                iconImage.color = Color.white;
            }

            if (countText != null)
                countText.text = string.Empty;
            if (expiredOverlay != null)
                expiredOverlay.SetActive(false);
            _isExpired = false;
            return;
        }

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(_boundItemID);
        int availableCount = InventoryManager.Instance.GetQuickBarAvailableCount(_slotIndex);
        _isExpired = availableCount <= 0;

        if (iconImage != null)
        {
            iconImage.sprite = definition != null ? definition.icon : null;
            iconImage.enabled = iconImage.sprite != null;
            iconImage.color = _isExpired ? new Color(0.5f, 0.5f, 0.5f, 0.5f) : Color.white;
        }

        if (countText != null)
            countText.text = availableCount > 0 ? availableCount.ToString() : "0";
        if (expiredOverlay != null)
            expiredOverlay.SetActive(_isExpired);
    }

    public void OnDrop(PointerEventData eventData)
    {
        InventorySlotUI dragSource = BackpackUIManager.CurrentDragSource;
        if (dragSource == null || InventoryManager.Instance == null)
            return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(dragSource.GridType, dragSource.SlotIndex);
        if (slotData == null || slotData.IsEmpty())
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(slotData.itemID);
        if (definition == null || definition.itemType != ItemType.UsableItem)
            return;

        InventoryManager.Instance.BindQuickBarSlot(_slotIndex, definition.itemID);
        _draggedToTarget = true;
        InventorySlotUI.HideDragGhost();
        Refresh();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            InventoryManager.Instance?.UnbindQuickBarSlot(_slotIndex);
            Refresh();
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
            QuickBarUIManager.Instance?.TryUseQuickBarItem(_slotIndex);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (string.IsNullOrEmpty(_boundItemID) || InventoryManager.Instance == null)
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(_boundItemID);
        if (definition == null)
            return;

        BackpackUIManager.Instance?.ShowTooltip(definition, new InventorySlotData
        {
            itemID = _boundItemID,
            count = InventoryManager.Instance.GetQuickBarAvailableCount(_slotIndex)
        }, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        BackpackUIManager.Instance?.HideTooltip();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (string.IsNullOrEmpty(_boundItemID) || InventoryManager.Instance == null)
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(_boundItemID);
        if (definition == null)
            return;

        _draggedToTarget = false;
        BackpackUIManager.Instance?.BeginQuickBarDrag(definition.icon);
        if (iconImage != null)
            iconImage.color = new Color(1f, 1f, 1f, 0.5f);
    }

    public void OnDrag(PointerEventData eventData)
    {
        BackpackUIManager.Instance?.UpdateExternalDragGhost(eventData.position, eventData.pressEventCamera);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        BackpackUIManager.Instance?.EndExternalDragGhost();
        if (iconImage != null)
            iconImage.color = _isExpired ? new Color(0.5f, 0.5f, 0.5f, 0.5f) : Color.white;

        if (!_draggedToTarget)
            InventoryManager.Instance?.UnbindQuickBarSlot(_slotIndex);
    }

    private void CacheReferences()
    {
        if (iconImage == null)
        {
            Transform iconTransform = transform.Find("Icon");
            iconImage = iconTransform != null ? iconTransform.GetComponent<Image>() : GetComponent<Image>();
        }

        if (countText == null)
            countText = GetComponentInChildren<TextMeshProUGUI>(true);
    }
}
