using UnityEngine;
using Core.Constants;
using Core.Events;
using Gameplay.Combat;

namespace Gameplay.Characters.Enemies
{
    [RequireComponent(typeof(Animator), typeof(Health))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [SerializeField] protected EnemyConfigSO? config;
        [SerializeField] protected Transform? playerTransform;

        protected Animator? anim;
        protected Collider2D? col;
        protected Health? health;
        protected PatrolMovement? patrol;
        protected bool IsDead => health != null && !health.IsAlive;
        protected bool PlayerDead { get; private set; }

        protected float Damage => config != null ? config.damage : 0f;

        protected virtual void Awake()
        {
            anim = GetComponent<Animator>();
            col = GetComponent<Collider2D>();
            health = GetComponent<Health>();
            patrol = GetComponentInParent<PatrolMovement>();
            if (anim == null || health == null)
                Debug.LogError($"[{name}] EnemyBase requires an Animator and Health on the prefab.", this);
            if (anim != null && config != null && config.animatorController != null)
                anim.runtimeAnimatorController = config.animatorController;
            TryResolveTarget();
        }

        protected bool TryResolveTarget()
        {
            if (playerTransform == null) playerTransform = GameConstants.FindPlayer();
            return playerTransform != null;
        }

        protected virtual void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<PlayerRespawnEvent>(OnPlayerRespawn);
        }

        protected virtual void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<PlayerRespawnEvent>(OnPlayerRespawn);
        }

        void OnPlayerDied(PlayerDiedEvent _)
        {
            PlayerDead = true;
            SetPatrol(false);
            if (!IsDead) anim?.SetTrigger(GameConstants.Anim.Win);
        }

        void OnPlayerRespawn(PlayerRespawnEvent _)
        {
            PlayerDead = false;
            if (!IsDead) SetPatrol(true);
        }

        protected void SetPatrol(bool enabled)
        {
            if (patrol != null) patrol.enabled = enabled;
        }

        // Animation event on Die: hide the corpse once the death clip finishes.
        public void Deactivate() => gameObject.SetActive(false);

        protected virtual void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag(GameConstants.Tags.Player)) collision.DamagePlayer(Damage);
        }
    }
}
