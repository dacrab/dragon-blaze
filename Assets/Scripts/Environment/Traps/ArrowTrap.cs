using UnityEngine;
using Core.Managers;
using Core.Services;
using Core.State;
using Gameplay.Combat;

namespace Environment.Traps
{
    public sealed class ArrowTrap : MonoBehaviour
    {
        [SerializeField] float attackCooldown = 1f;
        [SerializeField] Transform? firePoint;
        [SerializeField] GameObject[] arrows;
        [SerializeField] AudioClip arrowSound;

        float cooldownTimer;
        int arrowIndex;

        void Update()
        {
            if (!GameStateManager.IsCurrentlyPlaying) return;
            cooldownTimer += Time.deltaTime;
            if (cooldownTimer < attackCooldown) return;
            if (ServiceLocator.Get<IPlayer>() is not { IsInvisible: false }) return;
            Attack();
        }

        void Attack()
        {
            cooldownTimer = 0;
            ServiceLocator.Get<IAudioManager>()?.PlaySound(arrowSound);
            if (firePoint == null) return;
            ProjectileBase.Fire(arrows, ref arrowIndex, firePoint.position)?.ActivateProjectile();
        }
    }
}
