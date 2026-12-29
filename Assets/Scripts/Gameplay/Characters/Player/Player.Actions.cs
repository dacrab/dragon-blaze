using System;
using System.Threading;
using UnityEngine;
using Core.Constants;
using Core.Events;
using Core.GameFeel;
using Core.Managers;
using Core.Services;
using Core.State;
using Gameplay.Combat;

namespace Gameplay.Characters.Player
{
    public sealed partial class Player
    {
        Health? health;

        bool CanAct()
        {
            if (interacting || !GameStateManager.IsCurrentlyPlaying) return false;
            if (health == null) health = GetComponent<Health>();
            return health == null || health.IsAlive;
        }

        void OnMove(float x) => horizontalInput = CanAct() ? x : 0;
        void OnDialogueChanged(DialogueStateChangedEvent e) => interacting = e.Open;

        void OnJump()
        {
            if (!CanAct()) return;
            if (wallSliding) { WallJump(); return; }
            bool canCoyote = coyoteTimer > 0;
            if (!IsGrounded && !canCoyote && jumpCount <= 0) return;
            rb.linearVelocity = new(rb.linearVelocity.x, JumpPower);
            ServiceLocator.Get<IAudioManager>()?.PlaySound(jumpSound);
            SpawnVfx(jumpVfx);
            var jumpCfg = GameFeelConfig.Default;
            squash?.Kick(0.86f, jumpCfg != null ? jumpCfg.jumpStretch : 1.22f, jumpCfg != null ? jumpCfg.squashDuration : 0.18f);
            if (!IsGrounded && !canCoyote) jumpCount--;
            if (canCoyote) coyoteTimer = 0;
        }

        void OnJumpCanceled()
        {
            if (!CanAct()) return;
            if (rb.linearVelocity.y > 0)
                rb.linearVelocity = new(rb.linearVelocity.x, rb.linearVelocity.y * config.jumpCancelMultiplier);
        }

        void OnDash()
        {
            if (!CanAct() || dashing || Mathf.Abs(horizontalInput) < config.movementThreshold) return;
            dashing = true;
            dashRestoreGravity = rb.gravityScale;
            rb.gravityScale = 0;
            rb.linearVelocity = new(transform.localScale.x * config.dashSpeed, 0);
            ServiceLocator.Get<IAudioManager>()?.PlaySound(dashSound);
            SpawnVfx(dashVfx);
            var dashCfg = GameFeelConfig.Default;
            squash?.Kick(dashCfg != null ? dashCfg.dashStretch : 1.3f, 0.76f, 0.16f);
            dashGhostTimer = 0f;
            ReplaceCts(ref dashCts);
            _ = EndDashAsync(dashCts!.Token);
        }

        /// <summary>Cancels any active dash and restores gravity. Safe to call from any teardown path,
        /// so a pause or respawn mid-dash can't leave the player frozen at zero gravity.</summary>
        void CancelDash()
        {
            ReplaceCts(ref dashCts, replace: false);
            StopDash();
        }

        void StopDash()
        {
            if (!dashing) return;
            dashing = false;
            rb.gravityScale = dashRestoreGravity;
        }

        async Awaitable EndDashAsync(CancellationToken ct)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(config.dashDuration, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            StopDash();
        }

        void OnAttack()
        {
            if (!CanAct()) return;
            if (attackTimer < config.attackCooldown) return;
            if (Mathf.Abs(rb.linearVelocity.x) > config.velocityThreshold || !IsGrounded) return;
            ServiceLocator.Get<IAudioManager>()?.PlaySound(fireballSound);
            anim.SetTrigger(GameConstants.Anim.Attack);
            attackTimer = 0;
            if (firePoint == null) return;
            ProjectileBase.Fire(fireballs, ref fireballIndex, firePoint.position)?
                .SetDirection(Mathf.Sign(transform.localScale.x));
        }

        void WallJump()
        {
            wallSliding = false;
            wallJumpTimer = config.wallJumpTime;
            jumpCount = config.extraJumps;
            float dir = -transform.localScale.x;
            rb.linearVelocity = new(dir * config.wallJumpForce, JumpPower);
            Flip();
            ServiceLocator.Get<IAudioManager>()?.PlaySound(jumpSound);
            SpawnVfx(jumpVfx);
            var jumpCfg = GameFeelConfig.Default;
            squash?.Kick(0.86f, jumpCfg != null ? jumpCfg.jumpStretch : 1.22f, jumpCfg != null ? jumpCfg.squashDuration : 0.18f);
        }
    }
}
