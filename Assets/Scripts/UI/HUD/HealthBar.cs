using UnityEngine;
using UnityEngine.UI;
using Core.Constants;
using Core.Events;
using Gameplay.Combat;

namespace UI.HUD
{
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField] Image currentHealthBar;

        void OnEnable()
        {
            EventBus.Subscribe<HealthChangedEvent>(UpdateHealthUI);
            // The player may have raised its initial HealthChangedEvent before this bar subscribed.
            RefreshFromPlayer();
        }

        void OnDisable() => EventBus.Unsubscribe<HealthChangedEvent>(UpdateHealthUI);

        void RefreshFromPlayer()
        {
            var health = GameConstants.FindPlayer()?.GetComponent<Health>();
            if (health != null) UpdateHealthUI(health.CurrentHealth, health.MaxHealth);
        }

        void UpdateHealthUI(HealthChangedEvent e) => UpdateHealthUI(e.Current, e.Max);

        void UpdateHealthUI(float current, float max)
        {
            if (max > 0 && currentHealthBar != null)
                currentHealthBar.fillAmount = current / max;
        }
    }
}
