using UnityEngine;
using UnityEngine.UI;

public class HUDHealthBar : MonoBehaviour
{
    [SerializeField] private Health targetHealth;
    [SerializeField] private Image fillImage;
    [SerializeField] private Slider slider;

    private void Start()
    {
        if (targetHealth == null)
        {
            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerMovement != null)
                targetHealth = playerMovement.GetComponent<Health>();
        }

        Subscribe();
        RefreshImmediate();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        if (targetHealth == null)
            return;

        targetHealth.Damaged -= OnDamaged;
        targetHealth.Died -= OnDied;
    }

    private void Subscribe()
    {
        if (targetHealth == null)
            return;

        targetHealth.Damaged -= OnDamaged;
        targetHealth.Damaged += OnDamaged;
        targetHealth.Died -= OnDied;
        targetHealth.Died += OnDied;
    }

    private void OnDamaged(int currentHealth, int maxHealth)
    {
        float normalized = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
        if (fillImage != null) fillImage.fillAmount = normalized;
        if (slider != null) slider.value = normalized;
    }

    private void OnDied()
    {
        OnDamaged(0, targetHealth != null ? targetHealth.maxHealth : 1);
    }

    private void RefreshImmediate()
    {
        if (targetHealth != null)
            OnDamaged(targetHealth.currentHealth, targetHealth.maxHealth);
    }
}
