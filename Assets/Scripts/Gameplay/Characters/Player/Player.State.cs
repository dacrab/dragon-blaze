using System.Threading;
using UnityEngine;
using Core.Constants;
using Core.Events;
using Core.GameFeel;
using Core.Managers;
using Core.Pooling;
using Core.Services;

namespace Gameplay.Characters.Player
{
    public sealed partial class Player
    {
        void OnDeath(PlayerDiedEvent _)
        {
            SpawnVfx(deathVfx);
        }

        void OnRespawn(PlayerRespawnEvent _)
        {
            // Always respawn: with no checkpoint fall back to the spawn point,
            // otherwise the player is left dead while the UI has already resumed play.
            // A checkpoint stays armed for the rest of the level; its trigger collider was disabled on
            // pickup, so only a scene reload or a new checkpoint changes where the player returns.
            transform.position = checkpoint ?? spawnPosition;
            horizontalInput = 0;
            rb.linearVelocity = Vector2.zero;
            stats.Clear();
            CancelDash();
            jumpCount = config.extraJumps;
            coyoteTimer = config.coyoteTime;
            wallJumpTimer = 0;
            wallSliding = false;
            interacting = false;
            attackTimer = 0;
            fallSpeed = 0f;
            runDustTimer = 0f;
            wasGrounded = false;
            squash?.Kick(1f, 1f, 0.01f);
            anim.ResetTrigger(GameConstants.Anim.Die);
            anim.SetTrigger(GameConstants.Anim.Respawn);
        }

        void OnTriggerEnter2D(Collider2D col)
        {
            if (!col.CompareTag(GameConstants.Tags.Checkpoint)) return;
            // Store the point, not the collider: the collider is disabled below and must never be re-enabled.
            checkpoint = col.transform.position;
            ServiceLocator.Get<IAudioManager>()?.PlaySound(checkpointSound);
            GameFeel.CheckpointPulse(col.transform.position);
            col.enabled = false;
            col.GetComponent<Animator>()?.SetTrigger(GameConstants.Anim.Activate);
        }

        /// <summary>Cancels and disposes the previous source so timers don't leak across resets.</summary>
        static void ReplaceCts(ref CancellationTokenSource? cts, bool replace = true)
        {
            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
                cts = null;
            }
            if (replace) cts = new CancellationTokenSource();
        }

        public bool HasCheckpoint() => checkpoint != null;

        public void AddModifier(PlayerStat stat, float factor, float duration) => stats.Add(stat, factor, duration);

        void SpawnVfx(GameObject prefab) => VfxPool.Spawn(prefab, transform.position, Quaternion.identity);
    }
}
