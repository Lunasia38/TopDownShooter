using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DiscardZoneUI : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image zoneImage;
    [SerializeField] private Color normalColor = new Color(0.5f, 0.2f, 0.2f, 0.3f);
    [SerializeField] private Color highlightColor = new Color(1f, 0.3f, 0.3f, 0.5f);

    private void Awake()
    {
        if (zoneImage != null)
            zoneImage.color = normalColor;
    }

    public void OnDrop(PointerEventData eventData)
    {
        InventorySlotUI dragSource = BackpackUIManager.CurrentDragSource;
        if (dragSource == null || BackpackUIManager.Instance == null || InventoryManager.Instance == null)
            return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(dragSource.GridType, dragSource.SlotIndex);
        if (slotData == null || slotData.IsEmpty())
            return;

        if (slotData.count > 1)
            BackpackUIManager.Instance.ShowAmountSelectPanel(dragSource.GridType, dragSource.SlotIndex, slotData.count, BackpackUIManager.Instance.OnDiscardConfirmed);
        else
            BackpackUIManager.Instance.OnDiscardConfirmed(dragSource.GridType, dragSource.SlotIndex, 1);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (zoneImage != null) zoneImage.color = highlightColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (zoneImage != null) zoneImage.color = normalColor;
    }
}
