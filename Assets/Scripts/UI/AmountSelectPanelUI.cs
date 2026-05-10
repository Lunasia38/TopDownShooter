using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AmountSelectPanelUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField amountInput;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button maxButton;
    [SerializeField] private Slider amountSlider;

    private Action<InventoryGridType, int, int> _onConfirm;
    private InventoryGridType _gridType;
    private int _slotIndex;
    private int _maxAmount;

    private void Awake()
    {
        if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirmClicked);
        if (cancelButton != null) cancelButton.onClick.AddListener(Hide);
        if (maxButton != null) maxButton.onClick.AddListener(SetToMax);
        if (amountSlider != null) amountSlider.onValueChanged.AddListener(OnSliderChanged);
        gameObject.SetActive(false);
    }

    public void Show(InventoryGridType gridType, int slotIndex, int maxAmount, Action<InventoryGridType, int, int> onConfirm)
    {
        _gridType = gridType;
        _slotIndex = slotIndex;
        _maxAmount = Mathf.Max(1, maxAmount);
        _onConfirm = onConfirm;

        if (amountInput != null) amountInput.text = _maxAmount.ToString();
        if (amountSlider != null)
        {
            amountSlider.minValue = 1;
            amountSlider.maxValue = _maxAmount;
            amountSlider.wholeNumbers = true;
            amountSlider.value = _maxAmount;
        }

        gameObject.SetActive(true);
        amountInput?.Select();
    }

    public void Hide()
    {
        _onConfirm = null;
        gameObject.SetActive(false);
    }

    private void OnConfirmClicked()
    {
        int amount = _maxAmount;
        if (amountInput != null)
            int.TryParse(amountInput.text, out amount);

        amount = Mathf.Clamp(amount, 1, _maxAmount);
        _onConfirm?.Invoke(_gridType, _slotIndex, amount);
        Hide();
    }

    private void SetToMax()
    {
        if (amountInput != null) amountInput.text = _maxAmount.ToString();
        if (amountSlider != null) amountSlider.value = _maxAmount;
    }

    private void OnSliderChanged(float value)
    {
        if (amountInput != null)
            amountInput.text = Mathf.RoundToInt(value).ToString();
    }
}
