using System;
using System.Threading;
using UnityEngine;
using Core.Constants;
using Core.Managers;
using Core.Services;
using Gameplay.Combat;

namespace Environment.Traps
{
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class FireTrap : MonoBehaviour
    {
        [SerializeField] float damage = 10f;
        [SerializeField] float activationDelay = 0.5f;
        [SerializeField] float activeTime = 2f;
        [SerializeField] Color warningColor = Color.red;
        [SerializeField] Color activeColor = Color.white;
        [SerializeField] AudioClip firetrapSound;

        Animator anim;
        SpriteRenderer sprite;
        bool active, activating;
        CancellationTokenSource? cycleCts;
        int cycleVersion;

        void Awake()
        {
            anim = GetComponent<Animator>();
            sprite = GetComponent<SpriteRenderer>();
        }

        void OnDestroy() => CancelCycle();

        void OnDisable() => CancelCycle();

        void OnTriggerEnter2D(Collider2D collision)
        {
            // Runs a single warn-then-fire cycle per entry; the player must exit and re-enter to start another.
            if (!collision.CompareTag(GameConstants.Tags.Player)) return;
            if (active || activating) return;
            CancelCycle();
            int version = cycleVersion;
            cycleCts = new CancellationTokenSource();
            activating = true;
            _ = ActivateAsync(cycleCts.Token, version);
        }

        void OnTriggerStay2D(Collider2D collision)
        {
            if (!active || !collision.CompareTag(GameConstants.Tags.Player)) return;
            if (collision.TryGetComponent<Health>(out var health))
                health.TakeDamagePerSecond(damage * Time.deltaTime);
        }

        void CancelCycle()
        {
            cycleVersion++;
            cycleCts?.Cancel();
            cycleCts?.Dispose();
            cycleCts = null;
            ResetCycleState();
        }

        void ResetCycleState()
        {
            active = false;
            activating = false;
            if (anim != null) anim.SetBool(GameConstants.Anim.Activated, false);
        }

        async Awaitable ActivateAsync(CancellationToken ct, int version)
        {
            try
            {
                sprite.color = warningColor;
                await Awaitable.WaitForSecondsAsync(activationDelay, ct);
                if (ct.IsCancellationRequested) return;
                ServiceLocator.Get<IAudioManager>()?.PlaySound(firetrapSound);
                sprite.color = activeColor;
                active = true;
                anim.SetBool(GameConstants.Anim.Activated, true);
                await Awaitable.WaitForSecondsAsync(activeTime, ct);
            }
            catch (OperationCanceledException)
            {
                // Cancelled by disable/destroy; reset only if this cycle is still the current one.
            }
            finally
            {
                // A cancelled cycle can resume after a rapid re-enable started a new one.
                if (version == cycleVersion) ResetCycleState();
            }
        }
    }
}
