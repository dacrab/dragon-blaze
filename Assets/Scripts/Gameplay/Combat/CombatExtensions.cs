using UnityEngine;
using Gameplay.Characters.Player;

namespace Gameplay.Combat
{
    /// <summary>Shared player-contact rules for traps, enemies, and projectiles.</summary>
    public static class CombatExtensions
    {
        public static bool IsInvisiblePlayer(this Collider2D collider) =>
            collider.TryGetComponent<Player>(out var player) && player.IsInvisible;

        /// <summary>Applies damage unless the target is an invisible player.</summary>
        public static void DamagePlayer(this Collider2D collider, float amount)
        {
            if (collider.IsInvisiblePlayer()) return;
            collider.DamagePlayerIgnoringInvisibility(amount);
        }

        /// <summary>Applies damage even when the target is an invisible player.</summary>
        public static void DamagePlayerIgnoringInvisibility(this Collider2D collider, float amount)
        {
            if (collider.TryGetComponent<Health>(out var health))
                health.TakeDamage(amount);
        }
    }
}
