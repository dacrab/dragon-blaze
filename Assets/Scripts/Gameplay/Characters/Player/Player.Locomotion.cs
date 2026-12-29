using UnityEngine;
using Core.Constants;
using Core.GameFeel;
using Gameplay.FX;

namespace Gameplay.Characters.Player
{
    public sealed partial class Player
    {
        void Update()
        {
            attackTimer += Time.deltaTime;
            if (wallJumpTimer > 0) wallJumpTimer -= Time.deltaTime;
            stats.Tick(Time.deltaTime);
            UpdateGroundCheck();
            if (IsGrounded && !wasGrounded) OnLanded(fallSpeed);
            if (IsGrounded) fallSpeed = 0f;
            wasGrounded = IsGrounded;
            UpdateRunDust();
            if (dashing) SpawnDashAfterimages();
            UpdateWallSlide();
            SetAnimBool(groundedId, IsGrounded);
            SetAnimBool(runId, Mathf.Abs(rb.linearVelocity.x) > config.velocityThreshold);
            if (IsGrounded) { coyoteTimer = config.coyoteTime; jumpCount = config.extraJumps; }
            else coyoteTimer -= Time.deltaTime;
        }

        void FixedUpdate()
        {
            if (!IsGrounded) fallSpeed = Mathf.Max(fallSpeed, -rb.linearVelocity.y);
            if (interacting || dashing || wallJumpTimer > 0) return;
            rb.linearVelocity = new(horizontalInput * Speed, rb.linearVelocity.y);
            if ((horizontalInput > config.movementThreshold && !facingRight) ||
                (horizontalInput < -config.movementThreshold && facingRight)) Flip();
        }

        void Flip()
        {
            facingRight = !facingRight;
            var s = transform.localScale;
            transform.localScale = new(-s.x, s.y, s.z);
        }

        void UpdateGroundCheck()
        {
            var hit = Physics2D.BoxCast(box.bounds.center, box.bounds.size, 0, Vector2.down,
                config.groundCheckExtraHeight, config.groundLayer);
            IsGrounded = hit.collider != null;
        }

        void UpdateWallSlide()
        {
            bool shouldCheck = !IsGrounded && Mathf.Abs(horizontalInput) > config.velocityThreshold;
            if (shouldCheck)
            {
                float dir = transform.localScale.x;
                var start = (Vector2)transform.position + new Vector2(dir * config.wallCheckOffsetX, config.wallCheckOffsetY);
                var hit = Physics2D.Linecast(start, start + Vector2.down * config.wallCheckLength, config.groundLayer);
                wallSliding = hit.collider != null;
                if (wallSliding)
                    rb.linearVelocity = new(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -config.wallSlideSpeed));
            }
            else wallSliding = false;

            if (wallSlideParticles != null)
            {
                if (wallSliding && !wallSlideParticles.isPlaying) wallSlideParticles.Play();
                else if (!wallSliding && wallSlideParticles.isPlaying) wallSlideParticles.Stop();
            }
        }

        void SetAnimBool(int id, bool value)
        {
            if (anim.GetBool(id) != value) anim.SetBool(id, value);
        }

        void OnLanded(float impactSpeed)
        {
            runDustTimer = 0f;
            if (impactSpeed < 2f) return;
            var cfg = GameFeelConfig.Default;
            float amount = Mathf.Clamp01(impactSpeed / 18f);
            if (impactSpeed >= 5f) GameFeel.DustBurst(transform.position + Vector3.down * 0.45f);
            float baseSquash = cfg != null ? cfg.landSquash : 0.72f;
            squash?.Kick(Mathf.Lerp(0.92f, 1.28f, amount), Mathf.Lerp(0.92f, baseSquash, amount), cfg != null ? cfg.squashDuration : 0.18f);
            if (impactSpeed >= (cfg != null ? cfg.hardLandingSpeed : 9f))
            {
                float shake = (cfg != null ? cfg.hardLandingShake : 0.25f) * Mathf.Clamp(impactSpeed / 18f, 0.6f, 1.5f);
                impulseSource?.GenerateImpulseWithForce(shake);
            }
        }

        void UpdateRunDust()
        {
            if (!IsGrounded || dashing || wallSliding || Mathf.Abs(rb.linearVelocity.x) < config.velocityThreshold)
            {
                runDustTimer = 0f;
                return;
            }
            runDustTimer -= Time.deltaTime;
            if (runDustTimer > 0f) return;
            runDustTimer = 0.22f;
            float dir = transform.localScale.x >= 0f ? 1f : -1f;
            GameFeel.RunDust(transform.position + new Vector3(-dir * 0.25f, -0.45f, 0f));
        }

        void SpawnDashAfterimages()
        {
            dashGhostTimer -= Time.deltaTime;
            if (dashGhostTimer > 0f) return;
            dashGhostTimer = 0.035f;
            if (spriteRenderer != null) Afterimage.Spawn(spriteRenderer, transform.position, transform.localScale, transform.localRotation);
        }
    }
}
