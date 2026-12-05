using UnityEngine;
using Gameplay.Combat;

namespace Gameplay.Items.Collectibles
{
    [CreateAssetMenu(fileName = "HealthEffect", menuName = "DragonBlaze/Collectibles/Health")]
    public sealed class HealthEffect : CollectibleEffect
    {
        [Min(0f)] public float amount = 25f;

        public override bool CanApply(GameObject collector) =>
            collector.TryGetComponent<Health>(out var health) && health.CurrentHealth < health.MaxHealth;

        public override void Apply(GameObject collector)
        {
            if (collector.TryGetComponent<Health>(out var health)) health.Heal(amount);
        }
    }
}
