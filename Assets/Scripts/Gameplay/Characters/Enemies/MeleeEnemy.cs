using UnityEngine;
using Core.Constants;
using Core.Managers;
using Core.Physics;
using Core.Services;
using Core.State;
using Gameplay.Combat;

namespace Gameplay.Characters.Enemies
{
    public sealed class MeleeEnemy : EnemyBase
    {
        float cooldownTimer;
        Health? playerHealth;
        float attackRangeSqr;
        Rigidbody2D? body;
        bool chasing;
        SpriteFacing facing;

        protected override void Awake()
        {
            base.Awake();
            body = KinematicBody.Prepare(this);
            facing = new(transform.localScale);
            if (config != null) attackRangeSqr = config.attackRange * config.attackRange;
        }

        void Update()
        {
            if (IsDead || PlayerDead || !GameStateManager.IsCurrentlyPlaying) return;
            if (!TryResolveTarget()) return;
            if (playerHealth == null && playerTransform != null) playerTransform.TryGetComponent(out playerHealth);
            cooldownTimer += Time.deltaTime;

            if (!InPatrolBounds())
            {
                SetPatrol(true);
                chasing = false;
                return;
            }

            SetPatrol(false);
            chasing = true;
            if (config != null && cooldownTimer >= config.attackCooldown && InAttackRange()) Attack();
        }

        void FixedUpdate()
        {
            if (!chasing || IsDead || PlayerDead || !GameStateManager.IsCurrentlyPlaying || playerTransform == null) return;
            float currentX = body != null ? body.position.x : transform.position.x;
            float dir = Mathf.Sign(playerTransform.position.x - currentX);
            float newX = currentX + dir * (config != null ? config.chaseSpeed : 0f) * Time.fixedDeltaTime;
            if (patrol == null || patrol.LeftEdge == null || patrol.RightEdge == null ||
                (newX >= patrol.LeftEdge.position.x && newX <= patrol.RightEdge.position.x))
            {
                KinematicBody.MoveTo(body, transform, new(newX, transform.position.y, transform.position.z));
                facing.Apply(transform, playerTransform.position.x - currentX);
                anim?.SetBool(GameConstants.Anim.Moving, true);
            }
        }

        void Attack()
        {
            cooldownTimer = 0f;
            ServiceLocator.Get<IAudioManager>()?.PlaySound(config?.attackSound);
            anim?.SetTrigger(GameConstants.Anim.MeleeAttack);
        }

        // Animation event on MeleeAttack: damage lands on the swing frame, not on trigger.
        void DamagePlayer()
        {
            if (IsDead || !InAttackRange()) return;
            playerHealth?.TakeDamage(Damage);
        }

        bool InPatrolBounds() =>
            patrol == null || patrol.LeftEdge == null || patrol.RightEdge == null ||
            (playerTransform != null && playerTransform.position.x >= patrol.LeftEdge.position.x &&
             playerTransform.position.x <= patrol.RightEdge.position.x);

        bool InAttackRange() =>
            playerTransform != null && (transform.position - playerTransform.position).sqrMagnitude <= attackRangeSqr;
    }
}
