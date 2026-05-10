using TMPro;
using UnityEngine;

public class TooltipUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI typeText;
    [SerializeField] private TextMeshProUGUI descText;
    [SerializeField] private TextMeshProUGUI statsText;
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Vector2 offset = new Vector2(24f, -24f);

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = transform as RectTransform;
        CanvasGroup cg = GetComponent<CanvasGroup>();
        if (cg == null)
            cg = gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;
        Hide();
    }

    public void Show(ItemDefinition definition, InventorySlotData slotData, Vector2 position)
    {
        if (definition == null)
            return;

        if (nameText != null) nameText.text = definition.itemName;
        if (typeText != null) typeText.text = definition.itemType.ToString();
        if (descText != null) descText.text = definition.description;
        if (statsText != null) statsText.text = BuildStats(definition, slotData);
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

    private string BuildStats(ItemDefinition definition, InventorySlotData slotData)
    {
        switch (definition.itemType)
        {
            case ItemType.Weapon:
                if (definition.weaponData == null) return string.Empty;
                return $"伤害={definition.weaponData.damage}\n射速={definition.weaponData.fireRate:F2}s\n剩余={slotData.remainingShots}";
            case ItemType.UsableItem:
                if (definition.usableItemData == null) return string.Empty;
                return $"效果={definition.usableItemData.effectType}\n数值={definition.usableItemData.effectValue}\n读条={definition.usableItemData.useTime:F1}s";
            case ItemType.Currency:
                return $"数量={slotData.count}";
            case ItemType.MaterialItem:
                return $"数量={slotData.count}/{Mathf.Max(1, definition.maxStack)}";
            default:
                return string.Empty;
        }
    }
}
