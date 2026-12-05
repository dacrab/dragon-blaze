using UnityEngine;
using Core.Events;
using Core.Services;
using Gameplay.Items.PowerUps;

namespace Gameplay.Items.Collectibles
{
    [CreateAssetMenu(fileName = "PowerUpEffect", menuName = "DragonBlaze/Collectibles/Power Up")]
    public sealed class PowerUpCollectibleEffect : CollectibleEffect
    {
        [SerializeField] PowerUpSO powerUp;
        [SerializeField, Min(0f)] float duration = 5f;
        [SerializeField] Sprite icon;

        public override bool CanApply(GameObject collector) =>
            powerUp != null && collector.TryGetComponent<IPlayer>(out _);

        public override void Apply(GameObject collector)
        {
            if (!CanApply(collector)) return;
            var player = collector.GetComponent<IPlayer>();
            powerUp.Apply(player, duration);
            EventBus.Raise(new PowerUpActivatedEvent(powerUp.name, icon, duration));
        }
    }
}
