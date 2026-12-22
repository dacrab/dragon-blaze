using UnityEngine;

namespace Gameplay.Combat
{
    /// <summary>Shared player-contact rule for traps, enemies, and projectiles.</summary>
    public static class CombatExtensions
    {
        public static void DamagePlayer(this Collider2D collider, float amount)
        {
            if (collider.TryGetComponent<Health>(out var health))
                health.TakeDamage(amount);
        }
    }
}
