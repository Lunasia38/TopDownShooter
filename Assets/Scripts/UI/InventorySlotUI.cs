using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class InventorySlotUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private Image borderImage;
    [SerializeField] private Color overflowBorderColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color normalBorderColor = new Color(0.5f, 0.5f, 0.5f);

    private InventoryGridType _gridType;
    private int _slotIndex;
    private bool _isOverflow;

    private static InventorySlotUI _dragSource;
    private static GameObject _dragGhost;
    private static Image _dragGhostImage;

    public static InventorySlotUI DragSource => _dragSource;
    public InventoryGridType GridType => _gridType;
    public int SlotIndex => _slotIndex;
    public bool IsOverflow => _isOverflow;
    public bool IsEmpty => iconImage == null || !iconImage.enabled || iconImage.sprite == null;

    private void Awake()
    {
        CacheReferences();
        Refresh(null);
    }

    public void Initialize(InventoryGridType gridType, int slotIndex)
    {
        _gridType = gridType;
        _slotIndex = slotIndex;
        CacheReferences();
        Refresh(null);
    }

    public void Refresh(InventorySlotData data)
    {
        CacheReferences();
        if (data == null || data.IsEmpty())
        {
            if (iconImage != null)
            {
                iconImage.enabled = false;
                iconImage.sprite = null;
                iconImage.color = Color.white;
            }

            if (countText != null)
                countText.text = string.Empty;

            if (borderImage != null)
                borderImage.color = normalBorderColor;

            _isOverflow = false;
            return;
        }

        ItemDefinition definition = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemDefinition(data.itemID) : null;
        if (iconImage != null)
        {
            iconImage.sprite = definition != null ? definition.icon : null;
            iconImage.enabled = iconImage.sprite != null;
            iconImage.color = Color.white;
        }

        if (countText != null)
            countText.text = data.count > 1 ? data.count.ToString() : string.Empty;

        _isOverflow = data.isOverflow;
        if (borderImage != null)
            borderImage.color = _isOverflow ? overflowBorderColor : normalBorderColor;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        InventorySlotData slotData = InventoryManager.Instance != null ? InventoryManager.Instance.GetSlotData(_gridType, _slotIndex) : null;
        if (slotData == null || slotData.IsEmpty())
            return;

        _dragSource = this;
        EnsureDragGhost();
        if (_dragGhostImage != null)
        {
            _dragGhostImage.sprite = iconImage != null ? iconImage.sprite : null;
            _dragGhostImage.enabled = _dragGhostImage.sprite != null;
            _dragGhostImage.color = new Color(1f, 1f, 1f, 0.75f);
            _dragGhostImage.SetNativeSize();
        }

        if (_dragGhost != null)
            _dragGhost.SetActive(true);

        if (iconImage != null)
            iconImage.color = new Color(1f, 1f, 1f, 0.5f);

        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_dragGhost == null || !_dragGhost.activeSelf)
            return;

        RectTransform parentRect = _dragGhost.transform.parent as RectTransform;
        if (parentRect == null)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out Vector2 localPosition))
            (_dragGhost.transform as RectTransform).localPosition = localPosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        HideDragGhost();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (_dragSource == null || _dragSource == this || _isOverflow)
            return;

        BackpackUIManager.Instance?.HandleDrop(_dragSource, this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            BackpackUIManager.Instance?.ShowContextMenu(_gridType, _slotIndex, eventData.position);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (InventoryManager.Instance == null)
            return;

        InventorySlotData slotData = InventoryManager.Instance.GetSlotData(_gridType, _slotIndex);
        if (slotData == null || slotData.IsEmpty())
            return;

        ItemDefinition definition = InventoryManager.Instance.GetItemDefinition(slotData.itemID);
        if (definition != null)
            BackpackUIManager.Instance?.ShowTooltip(definition, slotData, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        BackpackUIManager.Instance?.HideTooltip();
    }

    public static void HideDragGhost()
    {
        if (_dragGhost != null)
            _dragGhost.SetActive(false);
        if (_dragSource != null && _dragSource.iconImage != null)
            _dragSource.iconImage.color = Color.white;
        _dragSource = null;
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

        if (borderImage == null)
            borderImage = GetComponent<Image>();
    }

    private void EnsureDragGhost()
    {
        Canvas canvas = BackpackUIManager.Instance != null ? BackpackUIManager.Instance.RootCanvas : null;
        if (canvas == null)
            return;

        if (_dragGhost == null)
        {
            _dragGhost = new GameObject("DragGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            _dragGhost.transform.SetParent(canvas.transform, false);
            _dragGhost.transform.SetAsLastSibling();
            _dragGhost.GetComponent<CanvasGroup>().blocksRaycasts = false;
            _dragGhostImage = _dragGhost.GetComponent<Image>();
        }
        else if (_dragGhost.transform.parent != canvas.transform)
        {
            _dragGhost.transform.SetParent(canvas.transform, false);
            _dragGhost.transform.SetAsLastSibling();
        }
    }
}
