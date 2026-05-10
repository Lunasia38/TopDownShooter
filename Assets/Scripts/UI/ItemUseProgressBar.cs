using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemUseProgressBar : MonoBehaviour
{
    [SerializeField] private GameObject progressBarRoot;
    [SerializeField] private Image progressFill;
    [SerializeField] private TextMeshProUGUI progressText;

    private float _totalTime;
    private string _displayName = "使用中";

    private void Awake()
    {
        Hide();
    }

    public void Show(float totalTime, string displayName = "使用中")
    {
        _totalTime = Mathf.Max(0.01f, totalTime);
        _displayName = string.IsNullOrEmpty(displayName) ? "使用中" : displayName;
        if (progressBarRoot != null)
            progressBarRoot.SetActive(true);
        if (progressFill != null)
            progressFill.fillAmount = 0f;
        if (progressText != null)
            progressText.text = $"{_displayName}... {_totalTime:F1}s";
    }

    public void UpdateProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        if (progressFill != null)
            progressFill.fillAmount = progress;
        if (progressText != null)
            progressText.text = $"{_displayName}... {_totalTime * (1f - progress):F1}s";
    }

    public void Hide()
    {
        if (progressBarRoot != null)
            progressBarRoot.SetActive(false);
    }
}
